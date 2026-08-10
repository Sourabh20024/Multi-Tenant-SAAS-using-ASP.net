using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Resident.Dtos;

public sealed record ResidentSummaryDto(
    Guid Id,
    string FullName,
    string? Email,
    string MobileNumber,
    ResidentStatus Status,
    DateTimeOffset CreatedAt,
    string? CurrentProperty,
    string? CurrentRoom,
    string? CurrentBed,
    string? TemporaryPassword = null);

public sealed record ResidentDetailDto(
    Guid Id,
    string FullName,
    string? Email,
    string MobileNumber,
    DateTime DateOfBirth,
    GenderType Gender,
    DocumentType GovernmentIdType,
    string GovernmentIdNumber,
    string Address,
    ResidentStatus Status,
    DateTimeOffset CreatedAt,
    ResidentEmergencyContactDto? EmergencyContact,
    IReadOnlyList<ResidentDocumentDto> Documents,
    IReadOnlyList<ResidentStayDto> Stays);

public sealed record ResidentEmergencyContactDto(
    Guid Id,
    string Name,
    string Relationship,
    string MobileNumber);

public sealed record ResidentDocumentDto(
    Guid Id,
    DocumentType DocumentType,
    string FileName,
    string FileUrl,
    string VerificationStatus);

public sealed record ResidentStayDto(
    Guid Id,
    Guid ResidentId,
    Guid BedId,
    Guid PropertyId,
    string PropertyName,
    string RoomNumber,
    string BedLabel,
    DateTime CheckInDate,
    DateTime? CheckOutDate,
    bool IsActive,
    string? PgOwnerName = null);
