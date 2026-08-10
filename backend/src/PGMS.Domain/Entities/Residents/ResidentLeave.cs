using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Residents;

/// <summary>
/// Represents a period of leave taken by a resident.
/// </summary>
public class ResidentLeave : BaseAuditableEntity
{
    public Guid ResidentId { get; private set; }
    public LeaveType LeaveType { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public string? Reason { get; private set; }

    // Navigation
    public Resident? Resident { get; private set; }

    // EF Core constructor
    private ResidentLeave() { }

    public static ResidentLeave Create(
        Guid residentId,
        LeaveType leaveType,
        DateTime startDate,
        DateTime endDate,
        string? reason)
    {
        if (endDate < startDate)
            throw new ArgumentException("End date cannot be before start date.");

        return new ResidentLeave
        {
            Id = Guid.NewGuid(),
            ResidentId = residentId,
            LeaveType = leaveType,
            StartDate = startDate,
            EndDate = endDate,
            Reason = reason?.Trim()
        };
    }
}
