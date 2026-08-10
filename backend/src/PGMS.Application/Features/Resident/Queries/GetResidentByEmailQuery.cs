using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Queries;

public sealed record GetResidentByEmailQuery(string Email) : IRequest<Result<ResidentDetailDto>>;

public sealed class GetResidentByEmailQueryHandler(
    IResidentRepository residentRepository)
    : IRequestHandler<GetResidentByEmailQuery, Result<ResidentDetailDto>>
{
    public async Task<Result<ResidentDetailDto>> Handle(GetResidentByEmailQuery request, CancellationToken cancellationToken)
    {
        var baseResident = await residentRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (baseResident is null)
            return Result<ResidentDetailDto>.Failure("Resident profile not found for the authenticated user.");

        var r = await residentRepository.GetWithDetailsAsync(baseResident.Id, cancellationToken);
        if (r is null)
            return Result<ResidentDetailDto>.Failure("Resident details not found.");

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
