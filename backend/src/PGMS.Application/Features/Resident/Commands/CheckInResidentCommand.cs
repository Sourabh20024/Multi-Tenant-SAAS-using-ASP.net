using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Entities.Residents;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Commands;

public sealed record CheckInResidentCommand(
    Guid ResidentId,
    Guid BedId,
    DateTime CheckInDate
) : IRequest<Result<ResidentDetailDto>>;

public sealed class CheckInResidentCommandValidator : AbstractValidator<CheckInResidentCommand>
{
    public CheckInResidentCommandValidator()
    {
        RuleFor(x => x.ResidentId).NotEmpty();
        RuleFor(x => x.BedId).NotEmpty();
        RuleFor(x => x.CheckInDate).NotEmpty().LessThanOrEqualTo(DateTime.Today.AddDays(1));
    }
}

public sealed class CheckInResidentCommandHandler(
    IResidentRepository residentRepository,
    IBedRepository bedRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CheckInResidentCommand, Result<ResidentDetailDto>>
{
    public async Task<Result<ResidentDetailDto>> Handle(CheckInResidentCommand request, CancellationToken cancellationToken)
    {
        var resident = await residentRepository.GetWithDetailsAsync(request.ResidentId, cancellationToken);
        if (resident is null)
        {
            var existsGlobally = await residentRepository.GetByIdIgnoreFiltersAsync(request.ResidentId, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");

            return Result<ResidentDetailDto>.Failure("Resident not found.");
        }

        var bed = await bedRepository.GetByIdAsync(request.BedId, cancellationToken);
        if (bed is null)
            return Result<ResidentDetailDto>.Failure("Bed not found.");

        if (!bed.IsAvailable)
            return Result<ResidentDetailDto>.Failure($"Bed '{bed.BedLabel}' is not available (status: {bed.Status}).");

        try
        {
            // Occupy the bed (this modifies Bed entity state. Note: IBedRepository implementations track changes)
            bed.Occupy();

            // Check in the resident (this adds the new stay record to the Resident entity's collection, tracked automatically)
            resident.CheckIn(bed.Id, bed.PropertyId, request.CheckInDate);
            
            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Fetch details to return
            return await GetResidentDetailAsync(resident.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            return Result<ResidentDetailDto>.Failure($"Check-in failed: {ex.Message}");
        }
    }

    private async Task<Result<ResidentDetailDto>> GetResidentDetailAsync(Guid id, CancellationToken cancellationToken)
    {
        var r = await residentRepository.GetWithDetailsAsync(id, cancellationToken);
        if (r is null)
            return Result<ResidentDetailDto>.Failure("Resident details not found.");

        var emergencyContact = r.EmergencyContacts.FirstOrDefault();
        var contactDto = emergencyContact == null ? null : new ResidentEmergencyContactDto(
            emergencyContact.Id, emergencyContact.Name, emergencyContact.Relationship, emergencyContact.MobileNumber);

        var docs = r.Documents.Select(d => new ResidentDocumentDto(
            d.Id, d.DocumentType, d.FileName, d.FileUrl, d.VerificationStatus)).ToList();

        var stays = await residentRepository.GetStaysHistoryAsync(id, cancellationToken);

        var detail = new ResidentDetailDto(
            r.Id, r.FullName, r.Email, r.MobileNumber, r.DateOfBirth, r.Gender, r.GovernmentIdType, r.GovernmentIdNumber, r.Address, r.Status, r.CreatedAt,
            contactDto, docs, stays);

        return Result<ResidentDetailDto>.Success(detail);
    }
}
