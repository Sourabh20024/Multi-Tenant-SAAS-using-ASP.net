using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Booking.Dtos;

public sealed record BookingDto(
    Guid Id,
    string FullName,
    string MobileNumber,
    string? Email,
    DateTime ExpectedCheckInDate,
    Guid PropertyId,
    string? PropertyName,
    Guid? BedId,
    string? RoomNumber,
    string? BedLabel,
    BookingStatus Status,
    string? RejectionReason,
    string? Notes,
    int? WaitlistPriority,
    DateTimeOffset CreatedAt
);

public sealed record BookingHistoryDto(
    Guid Id,
    BookingStatus FromStatus,
    BookingStatus ToStatus,
    string? Notes,
    DateTimeOffset CreatedAt
);

public sealed record BookingDashboardDto(
    int PendingCount,
    int ApprovedCount,
    int TodayCheckInsCount,
    int WaitlistedCount
);
