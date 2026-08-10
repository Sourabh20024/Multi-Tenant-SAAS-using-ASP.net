using FluentAssertions;
using PGMS.Domain.Entities.Bookings;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Booking;

/// <summary>
/// Domain unit tests for Booking aggregates.
/// </summary>
public sealed class BookingDomainTests
{
    [Fact]
    public void CreateBooking_WithValidInputs_CreatesAndInitializesCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var propertyId = Guid.NewGuid();
        var expectedCheckIn = DateTime.Today.AddDays(7);

        var booking = Domain.Entities.Bookings.Booking.Create(
            tenantId, "Anoop Nair", "9946012345", "anoop@example.com",
            expectedCheckIn, propertyId, "Need ground floor");

        booking.FullName.Should().Be("Anoop Nair");
        booking.MobileNumber.Should().Be("9946012345");
        booking.Email.Should().Be("anoop@example.com");
        booking.ExpectedCheckInDate.Should().Be(expectedCheckIn);
        booking.PropertyId.Should().Be(propertyId);
        booking.Notes.Should().Be("Need ground floor");
        booking.Status.Should().Be(BookingStatus.Pending);
        booking.BedId.Should().BeNull();
        booking.WaitlistPriority.Should().BeNull();
        booking.History.Should().HaveCount(1);
        booking.History.First().ToStatus.Should().Be(BookingStatus.Pending);
    }

    [Fact]
    public void CreateBooking_WithPastCheckInDate_ThrowsArgumentException()
    {
        var act = () => Domain.Entities.Bookings.Booking.Create(
            Guid.NewGuid(), "Anoop Nair", "9946012345", "anoop@example.com",
            DateTime.UtcNow.Date.AddDays(-1), Guid.NewGuid());

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UpdateBooking_WithValidInputs_UpdatesProperties()
    {
        var booking = Domain.Entities.Bookings.Booking.Create(
            Guid.NewGuid(), "Anoop Nair", "9946012345", "anoop@example.com",
            DateTime.Today.AddDays(7), Guid.NewGuid(), "Old note");

        var newPropertyId = Guid.NewGuid();
        var newCheckIn = DateTime.Today.AddDays(10);

        booking.UpdateDetails("Anoop N.", "9946012346", "anoop.nair@example.com",
            newCheckIn, newPropertyId, "New note");

        booking.FullName.Should().Be("Anoop N.");
        booking.MobileNumber.Should().Be("9946012346");
        booking.Email.Should().Be("anoop.nair@example.com");
        booking.ExpectedCheckInDate.Should().Be(newCheckIn);
        booking.PropertyId.Should().Be(newPropertyId);
        booking.Notes.Should().Be("New note");
    }

    [Fact]
    public void Approve_PendingBooking_StateTransitionsToApproved()
    {
        var booking = Domain.Entities.Bookings.Booking.Create(
            Guid.NewGuid(), "Anoop Nair", "9946012345", "anoop@example.com",
            DateTime.Today.AddDays(7), Guid.NewGuid());

        var bedId = Guid.NewGuid();

        booking.Approve(bedId);

        booking.Status.Should().Be(BookingStatus.Approved);
        booking.BedId.Should().Be(bedId);
        booking.History.Should().HaveCount(2);
        booking.History.Last().FromStatus.Should().Be(BookingStatus.Pending);
        booking.History.Last().ToStatus.Should().Be(BookingStatus.Approved);
    }

    [Fact]
    public void Waitlist_PendingBooking_SetsWaitlistedAndPriority()
    {
        var booking = Domain.Entities.Bookings.Booking.Create(
            Guid.NewGuid(), "Anoop Nair", "9946012345", "anoop@example.com",
            DateTime.Today.AddDays(7), Guid.NewGuid());

        booking.Waitlist(3);

        booking.Status.Should().Be(BookingStatus.Waitlisted);
        booking.WaitlistPriority.Should().Be(3);
        booking.History.Should().HaveCount(2);
    }

    [Fact]
    public void CheckIn_ApprovedBooking_CompletesBookingAndCheckedInState()
    {
        var booking = Domain.Entities.Bookings.Booking.Create(
            Guid.NewGuid(), "Anoop Nair", "9946012345", "anoop@example.com",
            DateTime.Today.AddDays(7), Guid.NewGuid());

        booking.Approve(Guid.NewGuid());
        booking.CheckIn();

        booking.Status.Should().Be(BookingStatus.CheckedIn);
        booking.History.Should().HaveCount(3);
    }

    [Fact]
    public void CheckIn_PendingBooking_ThrowsInvalidOperationException()
    {
        var booking = Domain.Entities.Bookings.Booking.Create(
            Guid.NewGuid(), "Anoop Nair", "9946012345", "anoop@example.com",
            DateTime.Today.AddDays(7), Guid.NewGuid());

        var act = () => booking.CheckIn();
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Cancel_ApprovedBooking_ReleasesReservedBedState()
    {
        var booking = Domain.Entities.Bookings.Booking.Create(
            Guid.NewGuid(), "Anoop Nair", "9946012345", "anoop@example.com",
            DateTime.Today.AddDays(7), Guid.NewGuid());

        booking.Approve(Guid.NewGuid());
        booking.Cancel("Customer changed plans");

        booking.Status.Should().Be(BookingStatus.Cancelled);
        booking.BedId.Should().BeNull();
    }
}
