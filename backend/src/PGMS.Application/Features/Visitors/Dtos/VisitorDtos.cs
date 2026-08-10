using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Visitors.Dtos;

// ── Visitor ──────────────────────────────────────────────────────────────────
public sealed record VisitorDto(
    Guid Id,
    string FullName,
    string MobileNumber,
    DocumentType GovtIdType,
    string GovtIdNumber,
    bool IsBlacklisted,
    string? BlacklistReason,
    DateTimeOffset CreatedAt
);

// ── Visitor Pass ─────────────────────────────────────────────────────────────
public sealed record VisitorPassDto(
    Guid Id,
    Guid VisitorVisitId,
    string PassCode,
    string? QRCodeUrl,
    DateTime ExpireAt,
    bool IsUsed
);

// ── Visitor Visit ─────────────────────────────────────────────────────────────
public sealed record VisitorVisitDto(
    Guid Id,
    Guid VisitorId,
    string VisitorName,
    string VisitorMobile,
    Guid ResidentId,
    string ResidentName,
    Guid PropertyId,
    string PropertyName,
    DateTime VisitDate,
    string Purpose,
    DateTimeOffset? CheckInTime,
    DateTimeOffset? CheckOutTime,
    VisitStatus Status,
    string? RejectionReason,
    VisitorPassDto? Pass,
    DateTimeOffset CreatedAt
);

// ── Blacklist ─────────────────────────────────────────────────────────────────
public sealed record VisitorBlacklistDto(
    Guid Id,
    string MobileNumber,
    string Reason,
    bool IsActive,
    DateTimeOffset CreatedAt
);

// ── Paged List ────────────────────────────────────────────────────────────────
public sealed record PagedVisitorVisitsDto(
    IReadOnlyList<VisitorVisitDto> Items,
    int TotalCount,
    int Page,
    int PageSize
);
