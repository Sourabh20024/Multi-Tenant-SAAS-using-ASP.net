using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Commands;

public sealed record UpdateResidentCommand(
    Guid Id,
    string FullName,
    string? Email,
    string MobileNumber,
    DateTime DateOfBirth,
    GenderType Gender,
    DocumentType GovernmentIdType,
    string GovernmentIdNumber,
    string Address
) : IRequest<Result<ResidentSummaryDto>>;

public sealed class UpdateResidentCommandValidator : AbstractValidator<UpdateResidentCommand>
{
    public UpdateResidentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MinimumLength(3).WithMessage("Full name must be at least 3 characters.")
            .MaximumLength(150).WithMessage("Full name cannot exceed 150 characters.");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.")
            .When(x => !string.IsNullOrEmpty(x.Email));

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

public sealed class UpdateResidentCommandHandler(
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateResidentCommand, Result<ResidentSummaryDto>>
{
    public async Task<Result<ResidentSummaryDto>> Handle(UpdateResidentCommand request, CancellationToken cancellationToken)
    {
        var resident = await residentRepository.GetByIdAsync(request.Id, cancellationToken);
        if (resident is null)
        {
            var existsGlobally = await residentRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");

            return Result<ResidentSummaryDto>.Failure("Resident not found.");
        }

        if (await residentRepository.ExistsWithMobileExcludingAsync(request.MobileNumber, request.Id, cancellationToken))
            return Result<ResidentSummaryDto>.Failure($"A resident with mobile number '{request.MobileNumber}' already exists.");

        if (await residentRepository.ExistsWithGovernmentIdExcludingAsync(request.GovernmentIdNumber, request.Id, cancellationToken))
            return Result<ResidentSummaryDto>.Failure($"A resident with government ID number '{request.GovernmentIdNumber}' already exists.");

        resident.UpdateDetails(
            request.FullName,
            request.Email,
            request.MobileNumber,
            request.DateOfBirth,
            request.Gender,
            request.GovernmentIdType,
            request.GovernmentIdNumber,
            request.Address);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Fetch accommodation details via stay history
        var stays = await residentRepository.GetStaysHistoryAsync(resident.Id, cancellationToken);
        var activeStay = stays.FirstOrDefault(s => s.IsActive);

        var dto = new ResidentSummaryDto(
            resident.Id,
            resident.FullName,
            resident.Email,
            resident.MobileNumber,
            resident.Status,
            resident.CreatedAt,
            activeStay?.PropertyName,
            activeStay?.RoomNumber,
            activeStay?.BedLabel);

        return Result<ResidentSummaryDto>.Success(dto);
    }
}
