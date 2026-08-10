using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Entities.Residents;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Commands;

public sealed record RecordLeaveCommand(
    Guid ResidentId,
    LeaveType LeaveType,
    DateTime StartDate,
    DateTime EndDate,
    string? Reason
) : IRequest<Result<ResidentDetailDto>>;

public sealed class RecordLeaveCommandValidator : AbstractValidator<RecordLeaveCommand>
{
    public RecordLeaveCommandValidator()
    {
        RuleFor(x => x.ResidentId).NotEmpty();
        RuleFor(x => x.LeaveType).IsInEnum();
        RuleFor(x => x.StartDate).NotEmpty();
        RuleFor(x => x.EndDate).NotEmpty()
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("End date must be on or after start date.");
    }
}

public sealed class RecordLeaveCommandHandler(
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RecordLeaveCommand, Result<ResidentDetailDto>>
{
    public async Task<Result<ResidentDetailDto>> Handle(RecordLeaveCommand request, CancellationToken cancellationToken)
    {
        var resident = await residentRepository.GetWithDetailsAsync(request.ResidentId, cancellationToken);
        if (resident is null)
        {
            var existsGlobally = await residentRepository.GetByIdIgnoreFiltersAsync(request.ResidentId, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");

            return Result<ResidentDetailDto>.Failure("Resident not found.");
        }

        try
        {
            resident.RecordLeave(request.LeaveType, request.StartDate, request.EndDate, request.Reason);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return await GetResidentDetailAsync(resident.Id, cancellationToken);
        }
        catch (Exception ex)
        {
            return Result<ResidentDetailDto>.Failure($"Recording leave failed: {ex.Message}");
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
