namespace PGMS.Domain.Enums;

/// <summary>
/// Status of a resident's complaint.
/// </summary>
public enum ComplaintStatus
{
    New = 0,
    Assigned = 1,
    InProgress = 2,
    WaitingForResident = 3,
    WaitingForVendor = 4,
    Resolved = 5,
    Closed = 6,
    Escalated = 7
}
