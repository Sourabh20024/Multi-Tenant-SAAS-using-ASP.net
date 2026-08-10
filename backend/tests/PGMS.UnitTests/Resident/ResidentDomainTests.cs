using FluentAssertions;
using PGMS.Domain.Entities.Residents;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Resident;

/// <summary>
/// Domain unit tests for Resident module aggregates.
/// </summary>
public sealed class ResidentDomainTests
{
    [Fact]
    public void CreateResident_WithValidInputs_CreatesAndInitializesCorrectly()
    {
        var resident = Domain.Entities.Residents.Resident.Create(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        resident.FullName.Should().Be("Ravi Kumar");
        resident.Email.Should().Be("ravi@example.com");
        resident.MobileNumber.Should().Be("9876543210");
        resident.DateOfBirth.Should().Be(DateTime.Today.AddYears(-25));
        resident.Gender.Should().Be(GenderType.Male);
        resident.GovernmentIdType.Should().Be(DocumentType.Aadhaar);
        resident.GovernmentIdNumber.Should().Be("123456789012");
        resident.Address.Should().Be("123 Main St");
        resident.Status.Should().Be(ResidentStatus.Registered);
        resident.IsDeleted.Should().Be(false);
    }

    [Fact]
    public void CreateResident_WithEmptyName_ThrowsArgumentException()
    {
        var act = () => Domain.Entities.Residents.Resident.Create(
            "", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UpdateResident_WithValidInputs_UpdatesProperties()
    {
        var resident = Domain.Entities.Residents.Resident.Create(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        resident.UpdateDetails("Ravi K.", "ravik@example.com", "9876543211", DateTime.Today.AddYears(-24),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "124 Main St");

        resident.FullName.Should().Be("Ravi K.");
        resident.Email.Should().Be("ravik@example.com");
        resident.MobileNumber.Should().Be("9876543211");
        resident.DateOfBirth.Should().Be(DateTime.Today.AddYears(-24));
        resident.Address.Should().Be("124 Main St");
    }

    [Fact]
    public void CheckIn_RegisteredResident_SetsActiveStatusAndCreatesStay()
    {
        var resident = Domain.Entities.Residents.Resident.Create(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        var bedId = Guid.NewGuid();
        var propertyId = Guid.NewGuid();
        var checkInDate = DateTime.Today;

        resident.CheckIn(bedId, propertyId, checkInDate);

        resident.Status.Should().Be(ResidentStatus.Active);
        resident.Stays.Should().HaveCount(1);
        
        var stay = resident.Stays.First();
        stay.ResidentId.Should().Be(resident.Id);
        stay.BedId.Should().Be(bedId);
        stay.PropertyId.Should().Be(propertyId);
        stay.CheckInDate.Should().Be(checkInDate);
        stay.IsActive.Should().BeTrue();
    }

    [Fact]
    public void CheckIn_ActiveResident_ThrowsInvalidOperationException()
    {
        var resident = Domain.Entities.Residents.Resident.Create(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        resident.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today);

        var act = () => resident.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void CheckOut_ActiveResident_SetsCheckedOutStatus()
    {
        var resident = Domain.Entities.Residents.Resident.Create(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        resident.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today);
        resident.CheckOut();

        resident.Status.Should().Be(ResidentStatus.CheckedOut);
    }

    [Fact]
    public void RecordLeave_ActiveResident_SetsOnLeaveStatusAndCreatesLeave()
    {
        var resident = Domain.Entities.Residents.Resident.Create(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        resident.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today);

        var startDate = DateTime.Today.AddDays(2);
        var endDate = DateTime.Today.AddDays(5);

        resident.RecordLeave(LeaveType.Vacation, startDate, endDate, "Going home");

        resident.Status.Should().Be(ResidentStatus.OnLeave);
        resident.Leaves.Should().HaveCount(1);

        var leave = resident.Leaves.First();
        leave.ResidentId.Should().Be(resident.Id);
        leave.LeaveType.Should().Be(LeaveType.Vacation);
        leave.StartDate.Should().Be(startDate);
        leave.EndDate.Should().Be(endDate);
        leave.Reason.Should().Be("Going home");
    }

    [Fact]
    public void RecordLeave_RegisteredResident_ThrowsInvalidOperationException()
    {
        var resident = Domain.Entities.Residents.Resident.Create(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        var act = () => resident.RecordLeave(LeaveType.Weekend, DateTime.Today, DateTime.Today.AddDays(2), "Weekend trip");
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ReturnFromLeave_OnLeaveResident_SetsActiveStatus()
    {
        var resident = Domain.Entities.Residents.Resident.Create(
            "Ravi Kumar", "ravi@example.com", "9876543210", DateTime.Today.AddYears(-25),
            GenderType.Male, DocumentType.Aadhaar, "123456789012", "123 Main St");

        resident.CheckIn(Guid.NewGuid(), Guid.NewGuid(), DateTime.Today);
        resident.RecordLeave(LeaveType.Weekend, DateTime.Today, DateTime.Today.AddDays(2), "Weekend trip");
        resident.ReturnFromLeave();

        resident.Status.Should().Be(ResidentStatus.Active);
    }
}
