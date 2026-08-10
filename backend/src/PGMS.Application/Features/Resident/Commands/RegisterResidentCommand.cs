using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Entities.Residents;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Commands;

public sealed record RegisterResidentCommand(
    string FullName,
    string? Email,
    string MobileNumber,
    DateTime DateOfBirth,
    GenderType Gender,
    DocumentType GovernmentIdType,
    string GovernmentIdNumber,
    string Address
) : IRequest<Result<ResidentSummaryDto>>;

public sealed class RegisterResidentCommandValidator : AbstractValidator<RegisterResidentCommand>
{
    public RegisterResidentCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MinimumLength(3).WithMessage("Full name must be at least 3 characters.")
            .MaximumLength(150).WithMessage("Full name cannot exceed 150 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email address is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.");

        RuleFor(x => x.MobileNumber)
            .NotEmpty().WithMessage("Mobile number is required.")
            .MaximumLength(20).WithMessage("Mobile number cannot exceed 20 characters.");

        RuleFor(x => x.DateOfBirth)
            .NotEmpty().WithMessage("Date of birth is required.")
            .LessThan(DateTime.Today).WithMessage("Date of birth must be in the past.");

        RuleFor(x => x.Gender)
            .IsInEnum().WithMessage("Invalid gender.");

        RuleFor(x => x.GovernmentIdType)
            .IsInEnum().WithMessage("Invalid government ID type.");

        RuleFor(x => x.GovernmentIdNumber)
            .NotEmpty().WithMessage("Government ID number is required.")
            .MaximumLength(50).WithMessage("Government ID number cannot exceed 50 characters.");

        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Address is required.")
            .MaximumLength(500).WithMessage("Address cannot exceed 500 characters.");
    }
}

public sealed class RegisterResidentCommandHandler(
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork,
    IIdentityService identityService,
    ICurrentTenantService currentTenantService)
    : IRequestHandler<RegisterResidentCommand, Result<ResidentSummaryDto>>
{
    public async Task<Result<ResidentSummaryDto>> Handle(RegisterResidentCommand request, CancellationToken cancellationToken)
    {
        if (await residentRepository.ExistsWithMobileAsync(request.MobileNumber, cancellationToken))
            return Result<ResidentSummaryDto>.Failure($"A resident with mobile number '{request.MobileNumber}' already exists.");

        if (await residentRepository.ExistsWithGovernmentIdAsync(request.GovernmentIdNumber, cancellationToken))
            return Result<ResidentSummaryDto>.Failure($"A resident with government ID number '{request.GovernmentIdNumber}' already exists.");

        // Generate temporary password
        var tempPassword = "Temp@" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        // Register the user
        var tenantId = currentTenantService.TenantId;
        var names = request.FullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var firstName = names.Length > 0 ? names[0] : request.FullName;
        var lastName = names.Length > 1 ? names[1] : string.Empty;

        var userResult = await identityService.RegisterAsync(
            email: request.Email!,
            password: tempPassword,
            firstName: firstName,
            lastName: lastName,
            phone: request.MobileNumber,
            role: "Tenant",
            tenantId: tenantId,
            ct: cancellationToken);

        if (!userResult.IsSuccess)
            return Result<ResidentSummaryDto>.Failure(userResult.Error!);

        var resident = Domain.Entities.Residents.Resident.Create(
            request.FullName,
            request.Email,
            request.MobileNumber,
            request.DateOfBirth,
            request.Gender,
            request.GovernmentIdType,
            request.GovernmentIdNumber,
            request.Address);

        residentRepository.Add(resident);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new ResidentSummaryDto(
            resident.Id,
            resident.FullName,
            resident.Email,
            resident.MobileNumber,
            resident.Status,
            resident.CreatedAt,
            null,
            null,
            null,
            tempPassword);

        return Result<ResidentSummaryDto>.Success(dto);
    }
}
