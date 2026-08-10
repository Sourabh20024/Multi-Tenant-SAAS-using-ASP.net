using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Bookings;

/// <summary>
/// Historical record of a booking status transition.
/// </summary>
public class BookingHistory : BaseEntity
{
    public Guid BookingId { get; private set; }
    public BookingStatus FromStatus { get; private set; }
    public BookingStatus ToStatus { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Navigation
    public Booking? Booking { get; private set; }

    // EF Core constructor
    private BookingHistory() { }

    public static BookingHistory Create(Guid bookingId, BookingStatus fromStatus, BookingStatus toStatus, string? notes = null)
    {
        return new BookingHistory
        {
            Id = Guid.NewGuid(), // Inherited from BaseEntity, protected setter.
            BookingId = bookingId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Notes = notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };
    }
}
