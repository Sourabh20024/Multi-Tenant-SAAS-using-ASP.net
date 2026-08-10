using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Entities.Residents;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Commands;

public sealed record CheckOutResidentCommand(
    Guid ResidentId,
    DateTime CheckOutDate
) : IRequest<Result<ResidentDetailDto>>;

public sealed class CheckOutResidentCommandValidator : AbstractValidator<CheckOutResidentCommand>
{
    public CheckOutResidentCommandValidator()
    {
        RuleFor(x => x.ResidentId).NotEmpty();
        RuleFor(x => x.CheckOutDate).NotEmpty().LessThanOrEqualTo(DateTime.Today.AddDays(1));
    }
}

public sealed class CheckOutResidentCommandHandler(
    IResidentRepository residentRepository,
    IBedRepository bedRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CheckOutResidentCommand, Result<ResidentDetailDto>>
{
    public async Task<Result<ResidentDetailDto>> Handle(CheckOutResidentCommand request, CancellationToken cancellationToken)
    {
        var resident = await residentRepository.GetWithDetailsAsync(request.ResidentId, cancellationToken);
        if (resident is null)
        {
            var existsGlobally = await residentRepository.GetByIdIgnoreFiltersAsync(request.ResidentId, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");

            return Result<ResidentDetailDto>.Failure("Resident not found.");
        }

        var activeStay = resident.Stays.FirstOrDefault(s => s.IsActive);
        if (activeStay is null)
            return Result<ResidentDetailDto>.Failure("Resident does not have an active stay.");

        try
        {
            resident.CheckOut();

            var bed = await bedRepository.GetByIdAsync(activeStay.BedId, cancellationToken);
            if (bed is not null)
            {
                // This updates Bed state. IBedRepository implementation tracks it.
                bed.Release();
            }

            activeStay.Close(request.CheckOutDate);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Fetch details to return
            return await GetResidentDetailAsync(resident.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            return Result<ResidentDetailDto>.Failure($"Check-out failed: {ex.Message}");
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
