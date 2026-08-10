using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Properties;

/// <summary>
/// Represents a physical PG property (building/hostel) owned by a Tenant.
/// A Tenant may own multiple properties. All queries are automatically scoped
/// to the ambient TenantId via the Global Query Filter (Phase 2).
/// </summary>
public class Property : BaseAuditableEntity
{
    /// <summary>Display name of the property (e.g. "Sunrise PG - Block A").</summary>
    public string Name { get; private set; } = default!;

    /// <summary>Street address.</summary>
    public string Address { get; private set; } = default!;

    /// <summary>City where the property is located.</summary>
    public string City { get; private set; } = default!;

    /// <summary>State/province.</summary>
    public string State { get; private set; } = default!;

    /// <summary>Postal/PIN code.</summary>
    public string PinCode { get; private set; } = default!;

    /// <summary>Optional contact phone number for the property office.</summary>
    public string? ContactPhone { get; private set; }

    /// <summary>Optional description or notes about the property.</summary>
    public string? Description { get; private set; }

    /// <summary>Total number of floors in the building.</summary>
    public int TotalFloors { get; private set; }

    /// <summary>Current operational status of the property.</summary>
    public PropertyStatus Status { get; private set; } = PropertyStatus.Active;

    /// <summary>True when the property is actively accepting residents.</summary>
    public bool IsActive => Status == PropertyStatus.Active;

    // Navigation
    private readonly List<Floor> _floors = [];
    /// <summary>All floors that belong to this property.</summary>
    public IReadOnlyCollection<Floor> Floors => _floors.AsReadOnly();

    // EF Core parameterless constructor
    private Property() { }

    /// <summary>
    /// Creates a new Property aggregate with required fields validated.
    /// Status defaults to Active.
    /// </summary>
    public static Property Create(
        string name,
        string address,
        string city,
        string state,
        string pinCode,
        int totalFloors,
        string? contactPhone = null,
        string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(pinCode);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalFloors, nameof(totalFloors));

        return new Property
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Address = address.Trim(),
            City = city.Trim(),
            State = state.Trim(),
            PinCode = pinCode.Trim(),
            TotalFloors = totalFloors,
            ContactPhone = contactPhone?.Trim(),
            Description = description?.Trim(),
            Status = PropertyStatus.Active
        };
    }

    /// <summary>Updates mutable property details. Name and address may change; status is unchanged.</summary>
    public void UpdateDetails(
        string name,
        string address,
        string city,
        string state,
        string pinCode,
        int totalFloors,
        string? contactPhone,
        string? description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(pinCode);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalFloors, nameof(totalFloors));

        Name = name.Trim();
        Address = address.Trim();
        City = city.Trim();
        State = state.Trim();
        PinCode = pinCode.Trim();
        TotalFloors = totalFloors;
        ContactPhone = contactPhone?.Trim();
        Description = description?.Trim();
    }

    /// <summary>Marks the property as active and accepting residents.</summary>
    public void Activate() => Status = PropertyStatus.Active;

    /// <summary>Marks the property as inactive (e.g. seasonal closure).</summary>
    public void Deactivate() => Status = PropertyStatus.Inactive;

    /// <summary>Puts the property under maintenance. No new check-ins allowed.</summary>
    public void SetUnderMaintenance() => Status = PropertyStatus.UnderMaintenance;
}
