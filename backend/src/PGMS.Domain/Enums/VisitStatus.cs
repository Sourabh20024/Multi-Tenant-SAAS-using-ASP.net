namespace PGMS.Domain.Enums;

/// <summary>
/// Status of a visitor visit request lifecycle.
/// </summary>
public enum VisitStatus
{
    PendingApproval = 0,
    Approved = 1,
    CheckedIn = 2,
    CheckedOut = 3,
    Rejected = 4,
    Expired = 5
}
