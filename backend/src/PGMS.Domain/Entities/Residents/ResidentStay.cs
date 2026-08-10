using PGMS.Domain.Common;

namespace PGMS.Domain.Entities.Residents;

/// <summary>
/// Represents a period of stay of a resident in a specific bed of a property.
/// Tracks check-in and checkout history.
/// </summary>
public class ResidentStay : BaseAuditableEntity
{
    public Guid ResidentId { get; private set; }
    public Guid BedId { get; private set; }
    public Guid PropertyId { get; private set; }
    public DateTime CheckInDate { get; private set; }
    public DateTime? CheckOutDate { get; private set; }
    public bool IsActive { get; private set; } = true;

    // Navigation
    public Resident? Resident { get; private set; }

    // EF Core constructor
    private ResidentStay() { }

    public static ResidentStay Create(
        Guid residentId,
        Guid bedId,
        Guid propertyId,
        DateTime checkInDate)
    {
        return new ResidentStay
        {
            ResidentId = residentId,
            BedId = bedId,
            PropertyId = propertyId,
            CheckInDate = checkInDate,
            IsActive = true
        };
    }

    public void Close(DateTime checkOutDate)
    {
        if (checkOutDate < CheckInDate)
            throw new ArgumentException("Checkout date cannot be before check-in date.");

        CheckOutDate = checkOutDate;
        IsActive = false;
    }
}
