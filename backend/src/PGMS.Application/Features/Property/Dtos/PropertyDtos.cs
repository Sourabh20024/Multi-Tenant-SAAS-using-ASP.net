using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Property.Dtos;

// ─── Property ────────────────────────────────────────────────────────────────

/// <summary>Data transfer object for a Property list item (lightweight).</summary>
public sealed record PropertySummaryDto(
    Guid Id,
    string Name,
    string City,
    string State,
    int TotalFloors,
    PropertyStatus Status,
    bool IsActive,
    DateTimeOffset CreatedAt,
    int OccupiedBeds,
    int TotalBeds);

/// <summary>Full property detail including floor/room/bed hierarchy.</summary>
public sealed record PropertyDetailDto(
    Guid Id,
    string Name,
    string Address,
    string City,
    string State,
    string PinCode,
    string? ContactPhone,
    string? Description,
    int TotalFloors,
    PropertyStatus Status,
    bool IsActive,
    DateTimeOffset CreatedAt,
    IReadOnlyList<FloorDto> Floors);

// ─── Floor ───────────────────────────────────────────────────────────────────

/// <summary>Data transfer object for a floor within a property.</summary>
public sealed record FloorDto(
    Guid Id,
    int FloorNumber,
    string FloorName,
    Guid PropertyId,
    int RoomCount,
    IReadOnlyList<RoomSummaryDto>? Rooms);

// ─── Room ────────────────────────────────────────────────────────────────────

/// <summary>Lightweight room summary for list views.</summary>
public sealed record RoomSummaryDto(
    Guid Id,
    string RoomNumber,
    RoomType RoomType,
    int Capacity,
    decimal MonthlyRent,
    RoomStatus Status,
    int OccupiedBeds,
    int AvailableBeds,
    IReadOnlyList<BedDto> Beds);

/// <summary>Full room detail including all beds.</summary>
public sealed record RoomDetailDto(
    Guid Id,
    string RoomNumber,
    RoomType RoomType,
    int Capacity,
    decimal MonthlyRent,
    string? Amenities,
    RoomStatus Status,
    Guid FloorId,
    Guid PropertyId,
    IReadOnlyList<BedDto> Beds);

// ─── Bed ─────────────────────────────────────────────────────────────────────

/// <summary>Data transfer object for a single Bed.</summary>
public sealed record BedDto(
    Guid Id,
    string BedLabel,
    BedStatus Status,
    bool IsAvailable,
    Guid RoomId,
    Guid PropertyId,
    string? RoomNumber = null);
