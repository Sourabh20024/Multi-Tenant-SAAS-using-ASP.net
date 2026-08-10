using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Visitors;

/// <summary>
/// Represents a scheduled or historical visit by a visitor to a resident in a property.
/// Manages visit approval and check-in/check-out transitions.
/// </summary>
public sealed class VisitorVisit : BaseAuditableEntity
{
    public Guid VisitorId { get; private set; }
    public Guid ResidentId { get; private set; }
    public Guid PropertyId { get; private set; }
    public DateTime VisitDate { get; private set; }
    public string Purpose { get; private set; } = default!;
    public DateTimeOffset? CheckInTime { get; private set; }
    public DateTimeOffset? CheckOutTime { get; private set; }
    public VisitStatus Status { get; private set; } = VisitStatus.PendingApproval;
    public string? RejectionReason { get; private set; }

    // Navigation
    public Visitor? Visitor { get; private set; }
    public VisitorPass? Pass { get; private set; }

    // EF Core constructor
    private VisitorVisit() { }

    /// <summary>Creates a new visit request in PendingApproval status.</summary>
    public static VisitorVisit Create(
        Guid visitorId,
        Guid residentId,
        Guid propertyId,
        DateTime visitDate,
        string purpose)
    {
        if (visitorId == Guid.Empty) throw new ArgumentException("VisitorId is required.");
        if (residentId == Guid.Empty) throw new ArgumentException("ResidentId is required.");
        if (propertyId == Guid.Empty) throw new ArgumentException("PropertyId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
        if (visitDate.Date < DateTime.UtcNow.Date)
            throw new ArgumentException("Visit date cannot be in the past.");

        return new VisitorVisit
        {
            Id = Guid.NewGuid(),
            VisitorId = visitorId,
            ResidentId = residentId,
            PropertyId = propertyId,
            VisitDate = visitDate.Date,
            Purpose = purpose.Trim(),
            Status = VisitStatus.PendingApproval
        };
    }

    /// <summary>Approves the visit request (generates a pass).</summary>
    public void Approve()
    {
        if (Status != VisitStatus.PendingApproval)
            throw new InvalidOperationException($"Cannot approve a visit in status '{Status}'.");
        Status = VisitStatus.Approved;
    }

    /// <summary>Rejects the visit request.</summary>
    public void Reject(string reason)
    {
        if (Status != VisitStatus.PendingApproval)
            throw new InvalidOperationException($"Cannot reject a visit in status '{Status}'.");
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Status = VisitStatus.Rejected;
        RejectionReason = reason.Trim();
    }

    /// <summary>Marks visitor as checked in. Pass code must be validated before calling this.</summary>
    public void CheckIn(DateTimeOffset checkInTime)
    {
        if (Status != VisitStatus.Approved)
            throw new InvalidOperationException($"Cannot check in a visit in status '{Status}'. Visit must be Approved first.");
        Status = VisitStatus.CheckedIn;
        CheckInTime = checkInTime;
    }

    /// <summary>Marks visitor as checked out.</summary>
    public void CheckOut(DateTimeOffset checkOutTime)
    {
        if (Status != VisitStatus.CheckedIn)
            throw new InvalidOperationException($"Cannot check out a visit in status '{Status}'.");
        Status = VisitStatus.CheckedOut;
        CheckOutTime = checkOutTime;
    }

    /// <summary>Expires the visit if it was not used in time.</summary>
    public void Expire()
    {
        if (Status != VisitStatus.PendingApproval && Status != VisitStatus.Approved)
            throw new InvalidOperationException($"Cannot expire a visit in status '{Status}'.");
        Status = VisitStatus.Expired;
    }
}
