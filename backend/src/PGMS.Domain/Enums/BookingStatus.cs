namespace PGMS.Domain.Enums;

/// <summary>
/// Status of a Booking request.
/// </summary>
public enum BookingStatus
{
    Pending = 0,
    Approved = 1,
    Cancelled = 2,
    Expired = 3,
    Rejected = 4,
    CheckedIn = 5,
    Waitlisted = 6
}
