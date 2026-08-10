using PGMS.Domain.Common;

namespace PGMS.Domain.Entities.Residents;

/// <summary>
/// Emergency contact or guardian for a resident.
/// </summary>
public class ResidentEmergencyContact : BaseAuditableEntity
{
    public Guid ResidentId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Relationship { get; private set; } = default!;
    public string MobileNumber { get; private set; } = default!;

    // Navigation
    public Resident? Resident { get; private set; }

    // EF Core constructor
    private ResidentEmergencyContact() { }

    public static ResidentEmergencyContact Create(
        Guid residentId,
        string name,
        string relationship,
        string mobileNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(relationship);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobileNumber);

        return new ResidentEmergencyContact
        {
            ResidentId = residentId,
            Name = name.Trim(),
            Relationship = relationship.Trim(),
            MobileNumber = mobileNumber.Trim()
        };
    }

    public void Update(string name, string relationship, string mobileNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(relationship);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobileNumber);

        Name = name.Trim();
        Relationship = relationship.Trim();
        MobileNumber = mobileNumber.Trim();
    }
}
