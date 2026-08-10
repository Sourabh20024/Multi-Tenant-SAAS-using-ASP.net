using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Commands;

public sealed record AddEmergencyContactCommand(
    Guid ResidentId,
    string Name,
    string Relationship,
    string MobileNumber
) : IRequest<Result<ResidentEmergencyContactDto>>;

public sealed class AddEmergencyContactCommandValidator : AbstractValidator<AddEmergencyContactCommand>
{
    public AddEmergencyContactCommandValidator()
    {
        RuleFor(x => x.ResidentId).NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Contact name is required.")
            .MaximumLength(150).WithMessage("Contact name cannot exceed 150 characters.");

        RuleFor(x => x.Relationship)
            .NotEmpty().WithMessage("Relationship is required.")
            .MaximumLength(50).WithMessage("Relationship cannot exceed 50 characters.");

        RuleFor(x => x.MobileNumber)
            .NotEmpty().WithMessage("Mobile number is required.")
            .MaximumLength(20).WithMessage("Mobile number cannot exceed 20 characters.");
    }
}

public sealed class AddEmergencyContactCommandHandler(
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<AddEmergencyContactCommand, Result<ResidentEmergencyContactDto>>
{
    public async Task<Result<ResidentEmergencyContactDto>> Handle(AddEmergencyContactCommand request, CancellationToken cancellationToken)
    {
        var resident = await residentRepository.GetWithDetailsAsync(request.ResidentId, cancellationToken);
        if (resident is null)
        {
            var existsGlobally = await residentRepository.GetByIdIgnoreFiltersAsync(request.ResidentId, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");

            return Result<ResidentEmergencyContactDto>.Failure("Resident not found.");
        }

        resident.SetEmergencyContact(request.Name, request.Relationship, request.MobileNumber);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var contact = resident.EmergencyContacts.First();

        var dto = new ResidentEmergencyContactDto(
            contact.Id,
            contact.Name,
            contact.Relationship,
            contact.MobileNumber);

        return Result<ResidentEmergencyContactDto>.Success(dto);
    }
}
