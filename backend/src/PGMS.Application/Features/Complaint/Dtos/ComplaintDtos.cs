using System;
using System.Collections.Generic;
using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Complaint.Dtos;

public sealed record ComplaintDto(
    Guid Id,
    string ComplaintNumber,
    string Title,
    string Description,
    string Category,
    ComplaintPriority Priority,
    ComplaintStatus Status,
    Guid ResidentId,
    string ResidentName,
    Guid PropertyId,
    string PropertyName,
    Guid? AssignedStaffId,
    string? AssignedStaffName,
    string? ResolutionSummary,
    DateTime? ResolvedAt,
    DateTime? SlaExpirationDate,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ComplaintNoteDto> Notes,
    ComplaintFeedbackDto? Feedback
);

public sealed record ComplaintNoteDto(
    Guid Id,
    Guid ComplaintId,
    Guid StaffId,
    string StaffName,
    string NoteText,
    bool IsInternalOnly,
    DateTimeOffset CreatedAt
);

public sealed record ComplaintFeedbackDto(
    Guid Id,
    Guid ComplaintId,
    int Rating,
    string? Comments,
    DateTimeOffset CreatedAt
);

public sealed record ComplaintStatsDto(
    int TotalCount,
    int NewCount,
    int AssignedCount,
    int InProgressCount,
    int ResolvedCount,
    int ClosedCount,
    int EscalatedCount,
    int CriticalCount
);
