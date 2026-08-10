using System;
using PGMS.Domain.Common;

namespace PGMS.Domain.Entities.Complaints;

/// <summary>
/// A private internal or public note related to a complaint, added by staff.
/// </summary>
public class ComplaintNote : BaseAuditableEntity
{
    public Guid ComplaintId { get; private set; }
    public Guid StaffId { get; private set; }
    public string NoteText { get; private set; } = default!;
    public bool IsInternalOnly { get; private set; }

    // EF Core parameterless constructor
    private ComplaintNote() { }

    public static ComplaintNote Create(Guid complaintId, Guid staffId, string noteText, bool isInternalOnly = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(noteText);
        
        return new ComplaintNote
        {
            Id = Guid.NewGuid(),
            ComplaintId = complaintId,
            StaffId = staffId,
            NoteText = noteText.Trim(),
            IsInternalOnly = isInternalOnly
        };
    }
}
