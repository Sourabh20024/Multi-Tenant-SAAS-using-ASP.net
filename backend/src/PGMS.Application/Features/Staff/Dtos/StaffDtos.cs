using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Staff.Dtos;

public sealed record StaffProfileDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    string? Specialization,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed record StaffShiftDto(
    Guid Id,
    Guid PropertyId,
    string PropertyName,
    Guid StaffId,
    string StaffName,
    string StaffRole,
    DateTime StartTime,
    DateTime EndTime,
    string Status,
    string? Notes);

public sealed record StaffLeaveDto(
    Guid Id,
    Guid StaffId,
    string StaffName,
    DateTime StartDate,
    DateTime EndDate,
    string Reason,
    string Status,
    string? RejectionReason);

public sealed record PagedStaffProfilesDto(
    IReadOnlyList<StaffProfileDto> Items,
    int TotalCount);

public sealed record PagedStaffShiftsDto(
    IReadOnlyList<StaffShiftDto> Items,
    int TotalCount);

public sealed record PagedStaffLeavesDto(
    IReadOnlyList<StaffLeaveDto> Items,
    int TotalCount);
