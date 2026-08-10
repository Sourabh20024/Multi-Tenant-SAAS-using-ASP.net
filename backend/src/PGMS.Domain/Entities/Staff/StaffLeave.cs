using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Staff;

public class StaffLeave : BaseAuditableEntity
{
    public Guid StaffId { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public string Reason { get; private set; } = default!;
    public LeaveApprovalStatus Status { get; private set; } = LeaveApprovalStatus.Pending;
    public string? RejectionReason { get; private set; }

    // Navigation
    public StaffProfile Staff { get; private set; } = default!;

    // EF Core constructor
    private StaffLeave() { }

    public static StaffLeave Create(
        Guid staffId,
        DateTime startDate,
        DateTime endDate,
        string reason,
        Guid? tenantId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (endDate < startDate)
            throw new ArgumentException("Leave EndDate cannot be before StartDate.");

        return new StaffLeave
        {
            Id = Guid.NewGuid(),
            StaffId = staffId,
            StartDate = startDate,
            EndDate = endDate,
            Reason = reason.Trim(),
            Status = LeaveApprovalStatus.Pending,
            TenantId = tenantId
        };
    }

    public void Approve()
    {
        if (Status != LeaveApprovalStatus.Pending)
            throw new InvalidOperationException("Only pending leaves can be approved.");

        Status = LeaveApprovalStatus.Approved;
        RejectionReason = null;
    }

    public void Reject(string? reason)
    {
        if (Status != LeaveApprovalStatus.Pending)
            throw new InvalidOperationException("Only pending leaves can be rejected.");

        Status = LeaveApprovalStatus.Rejected;
        RejectionReason = reason?.Trim();
    }
}
