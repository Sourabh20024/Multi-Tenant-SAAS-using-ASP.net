using FluentAssertions;
using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Property;

/// <summary>
/// Domain unit tests for Property module aggregates.
/// </summary>
public sealed class PropertyDomainTests
{
    // ────────────────────────────────────────────────────────────────────────
    // PROPERTY TESTS
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void CreateProperty_WithValidInputs_CreatesAndInitializesCorrectly()
    {
        var property = PGMS.Domain.Entities.Properties.Property.Create(
            "Greenwood PG", "123 Lane", "Mumbai", "Maharashtra", "400001", 3, "+919988776655", "A nice PG");

        property.Name.Should().Be("Greenwood PG");
        property.Address.Should().Be("123 Lane");
        property.City.Should().Be("Mumbai");
        property.State.Should().Be("Maharashtra");
        property.PinCode.Should().Be("400001");
        property.TotalFloors.Should().Be(3);
        property.ContactPhone.Should().Be("+919988776655");
        property.Description.Should().Be("A nice PG");
        property.Status.Should().Be(PropertyStatus.Active);
        property.IsActive.Should().BeTrue();
        property.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void CreateProperty_WithEmptyName_ThrowsArgumentException()
    {
        var act = () => PGMS.Domain.Entities.Properties.Property.Create(
            "", "Address", "Mumbai", "Maharashtra", "400001", 3);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UpdateProperty_WithValidInputs_UpdatesProperties()
    {
        var property = PGMS.Domain.Entities.Properties.Property.Create("Old Name", "Old Addr", "City", "State", "000", 2);

        property.UpdateDetails("New Name", "New Addr", "New City", "New State", "111", 2, "+91999", "New Desc");

        property.Name.Should().Be("New Name");
        property.Address.Should().Be("New Addr");
        property.City.Should().Be("New City");
        property.State.Should().Be("New State");
        property.PinCode.Should().Be("111");
        property.ContactPhone.Should().Be("+91999");
        property.Description.Should().Be("New Desc");
    }

    [Fact]
    public void ArchiveProperty_SetsStatusToInactiveAndIsActiveToFalse()
    {
        var property = PGMS.Domain.Entities.Properties.Property.Create("Name", "Addr", "City", "State", "000", 2);
        
        property.Deactivate();

        property.Status.Should().Be(PropertyStatus.Inactive);
        property.IsActive.Should().BeFalse();
    }

    // ────────────────────────────────────────────────────────────────────────
    // FLOOR, ROOM & BED TESTS
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void CreateFloor_SetsPropertiesCorrectly()
    {
        var propertyId = Guid.NewGuid();
        var floor = Floor.Create(propertyId, 1, "First Floor");

        floor.PropertyId.Should().Be(propertyId);
        floor.FloorNumber.Should().Be(1);
        floor.FloorName.Should().Be("First Floor");
    }

    [Fact]
    public void CreateRoom_SetsPropertiesCorrectly()
    {
        var floorId = Guid.NewGuid();
        var propertyId = Guid.NewGuid();

        var room = Room.Create(floorId, propertyId, "101", RoomType.Double, 2, 8500.00m, "With AC");

        room.FloorId.Should().Be(floorId);
        room.PropertyId.Should().Be(propertyId);
        room.RoomNumber.Should().Be("101");
        room.RoomType.Should().Be(RoomType.Double);
        room.Capacity.Should().Be(2);
        room.MonthlyRent.Should().Be(8500.00m);
        room.Amenities.Should().Be("With AC");
        room.Status.Should().Be(RoomStatus.Available);
    }

    [Fact]
    public void CreateBed_SetsPropertiesCorrectly()
    {
        var roomId = Guid.NewGuid();
        var propertyId = Guid.NewGuid();

        var bed = Bed.Create(roomId, propertyId, "101-A");

        bed.RoomId.Should().Be(roomId);
        bed.PropertyId.Should().Be(propertyId);
        bed.BedLabel.Should().Be("101-A");
        bed.Status.Should().Be(BedStatus.Available);
        bed.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void BedOccupy_UpdatesBedStatusToOccupied()
    {
        var bed = Bed.Create(Guid.NewGuid(), Guid.NewGuid(), "101-A");

        bed.Occupy();

        bed.Status.Should().Be(BedStatus.Occupied);
        bed.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public void BedRelease_ClearsStatusBackToAvailable()
    {
        var bed = Bed.Create(Guid.NewGuid(), Guid.NewGuid(), "101-A");

        bed.Occupy();
        bed.Release();

        bed.Status.Should().Be(BedStatus.Available);
        bed.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void BedSetMaintenance_PutsBedInMaintenance()
    {
        var bed = Bed.Create(Guid.NewGuid(), Guid.NewGuid(), "101-A");

        bed.SetMaintenance();

        bed.Status.Should().Be(BedStatus.Maintenance);
        bed.IsAvailable.Should().BeFalse();
    }
}
