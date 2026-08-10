using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Queries;

// ─────────────────────────────────────────────────────────────────────────────
// GET RESIDENT BY ID
// ─────────────────────────────────────────────────────────────────────────────

public sealed record GetResidentByIdQuery(Guid Id) : IRequest<Result<ResidentDetailDto>>;

public sealed class GetResidentByIdQueryHandler(
    IResidentRepository residentRepository)
    : IRequestHandler<GetResidentByIdQuery, Result<ResidentDetailDto>>
{
    public async Task<Result<ResidentDetailDto>> Handle(GetResidentByIdQuery request, CancellationToken cancellationToken)
    {
        var r = await residentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (r is null)
        {
            var existsGlobally = await residentRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");

            return Result<ResidentDetailDto>.Failure("Resident not found.");
        }

        var emergencyContact = r.EmergencyContacts.FirstOrDefault();
        var contactDto = emergencyContact == null ? null : new ResidentEmergencyContactDto(
            emergencyContact.Id, emergencyContact.Name, emergencyContact.Relationship, emergencyContact.MobileNumber);

        var docs = r.Documents
            .Select(d => new ResidentDocumentDto(
                d.Id, d.DocumentType, d.FileName, d.FileUrl, d.VerificationStatus))
            .ToList();

        var stays = await residentRepository.GetStaysHistoryAsync(r.Id, cancellationToken);

        var detail = new ResidentDetailDto(
            r.Id, r.FullName, r.Email, r.MobileNumber, r.DateOfBirth, r.Gender, r.GovernmentIdType, r.GovernmentIdNumber, r.Address, r.Status, r.CreatedAt,
            contactDto, docs, stays);

        return Result<ResidentDetailDto>.Success(detail);
    }
}
