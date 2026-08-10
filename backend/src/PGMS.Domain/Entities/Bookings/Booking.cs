using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Bookings;

/// <summary>
/// Represents a booking request and reservation for a prospective resident.
/// </summary>
public class Booking : BaseAuditableEntity, ITenantEntity
{
    private readonly List<BookingHistory> _history = [];

    public string FullName { get; private set; } = default!;
    public string MobileNumber { get; private set; } = default!;
    public string? Email { get; private set; }
    public DateTime ExpectedCheckInDate { get; private set; }
    public Guid PropertyId { get; private set; }
    public Guid? BedId { get; private set; } // Reserved bed ID (assigned after approval)
    public BookingStatus Status { get; private set; } = BookingStatus.Pending;
    public string? RejectionReason { get; private set; }
    public string? Notes { get; private set; }
    public int? WaitlistPriority { get; private set; }

    // Navigation
    public IReadOnlyCollection<BookingHistory> History => _history.AsReadOnly();

    // EF Core constructor
    private Booking() { }

    /// <summary>
    /// Creates a new Booking request.
    /// Default status is Pending.
    /// </summary>
    public static Booking Create(
        Guid? tenantId,
        string fullName,
        string mobileNumber,
        string? email,
        DateTime expectedCheckInDate,
        Guid propertyId,
        string? notes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobileNumber);

        if (fullName.Trim().Length < 3 || fullName.Trim().Length > 150)
            throw new ArgumentException("Applicant Name must be between 3 and 150 characters.");

        if (expectedCheckInDate.Date < DateTime.UtcNow.Date)
            throw new ArgumentException("Expected Check-in Date cannot be in the past.");

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FullName = fullName.Trim(),
            MobileNumber = mobileNumber.Trim(),
            Email = email?.Trim(),
            ExpectedCheckInDate = expectedCheckInDate,
            PropertyId = propertyId,
            Notes = notes?.Trim(),
            Status = BookingStatus.Pending
        };

        booking.AddHistory(BookingStatus.Pending, "Booking created in Pending status.");
        return booking;
    }

    /// <summary>
    /// Updates the booking request's details before completion.
    /// </summary>
    public void UpdateDetails(
        string fullName,
        string mobileNumber,
        string? email,
        DateTime expectedCheckInDate,
        Guid propertyId,
        string? notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobileNumber);

        if (fullName.Trim().Length < 3 || fullName.Trim().Length > 150)
            throw new ArgumentException("Applicant Name must be between 3 and 150 characters.");

        if (expectedCheckInDate.Date < DateTime.UtcNow.Date)
            throw new ArgumentException("Expected Check-in Date cannot be in the past.");

        FullName = fullName.Trim();
        MobileNumber = mobileNumber.Trim();
        Email = email?.Trim();
        ExpectedCheckInDate = expectedCheckInDate;
        PropertyId = propertyId;
        Notes = notes?.Trim();

        AddHistory(Status, "Booking details updated.");
    }

    /// <summary>
    /// Approves the booking and reserves the selected bed.
    /// </summary>
    public void Approve(Guid bedId)
    {
        if (Status != BookingStatus.Pending && Status != BookingStatus.Waitlisted)
            throw new InvalidOperationException($"Cannot approve booking in status {Status}.");

        var oldStatus = Status;
        Status = BookingStatus.Approved;
        BedId = bedId;
        WaitlistPriority = null; // Remove priority if promoted

        AddHistory(oldStatus, $"Booking approved. Reserved Bed ID: {bedId}.");
    }

    /// <summary>
    /// Rejects the booking.
    /// </summary>
    public void Reject(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (Status != BookingStatus.Pending && Status != BookingStatus.Waitlisted && Status != BookingStatus.Approved)
            throw new InvalidOperationException($"Cannot reject booking in status {Status}.");

        var oldStatus = Status;
        Status = BookingStatus.Rejected;
        RejectionReason = reason.Trim();
        BedId = null; // Release resource reservation
        WaitlistPriority = null;

        AddHistory(oldStatus, $"Booking rejected. Reason: {RejectionReason}");
    }

    /// <summary>
    /// Cancels the booking.
    /// </summary>
    public void Cancel(string? reason = null)
    {
        if (Status != BookingStatus.Pending && Status != BookingStatus.Waitlisted && Status != BookingStatus.Approved)
            throw new InvalidOperationException($"Cannot cancel booking in status {Status}.");

        var oldStatus = Status;
        Status = BookingStatus.Cancelled;
        BedId = null; // Release resource reservation
        WaitlistPriority = null;

        AddHistory(oldStatus, $"Booking cancelled by user. {(string.IsNullOrWhiteSpace(reason) ? "" : $"Reason: {reason}")}");
    }

    /// <summary>
    /// Promotes/Places booking into the Waitlist.
    /// </summary>
    public void Waitlist(int priority)
    {
        if (Status != BookingStatus.Pending && Status != BookingStatus.Waitlisted)
            throw new InvalidOperationException($"Cannot waitlist booking in status {Status}.");

        var oldStatus = Status;
        Status = BookingStatus.Waitlisted;
        WaitlistPriority = priority;
        BedId = null;

        AddHistory(oldStatus, $"Booking waitlisted with priority level {priority}.");
    }

    /// <summary>
    /// Expires the booking.
    /// </summary>
    public void Expire()
    {
        if (Status != BookingStatus.Approved && Status != BookingStatus.Pending && Status != BookingStatus.Waitlisted)
            throw new InvalidOperationException($"Cannot expire booking in status {Status}.");

        var oldStatus = Status;
        Status = BookingStatus.Expired;
        BedId = null;
        WaitlistPriority = null;

        AddHistory(oldStatus, "Booking expired due to inactivity.");
    }

    /// <summary>
    /// Completes the booking upon resident check-in.
    /// </summary>
    public void CheckIn()
    {
        if (Status != BookingStatus.Approved)
            throw new InvalidOperationException("Only approved bookings with a reserved bed can check in.");

        var oldStatus = Status;
        Status = BookingStatus.CheckedIn;
        WaitlistPriority = null;

        AddHistory(oldStatus, $"Check-in complete. Booking converted to Active resident.");
    }

    private void AddHistory(BookingStatus oldStatus, string note)
    {
        _history.Add(BookingHistory.Create(Id, oldStatus, Status, note));
    }
}
