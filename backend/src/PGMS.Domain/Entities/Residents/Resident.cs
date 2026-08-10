using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Residents;

/// <summary>
/// Represents a Resident registered in the PG Management platform.
/// Handles the core resident data and status transitions.
/// </summary>
public class Resident : BaseAuditableEntity
{
    public string FullName { get; private set; } = default!;
    public string? Email { get; private set; }
    public string MobileNumber { get; private set; } = default!;
    public DateTime DateOfBirth { get; private set; }
    public GenderType Gender { get; private set; }
    public DocumentType GovernmentIdType { get; private set; }
    public string GovernmentIdNumber { get; private set; } = default!;
    public string Address { get; private set; } = default!;
    public ResidentStatus Status { get; private set; } = ResidentStatus.Registered;

    // Navigation collections
    private readonly List<ResidentDocument> _documents = [];
    public IReadOnlyCollection<ResidentDocument> Documents => _documents.AsReadOnly();

    private readonly List<ResidentEmergencyContact> _emergencyContacts = [];
    public IReadOnlyCollection<ResidentEmergencyContact> EmergencyContacts => _emergencyContacts.AsReadOnly();

    private readonly List<ResidentStay> _stays = [];
    public IReadOnlyCollection<ResidentStay> Stays => _stays.AsReadOnly();

    private readonly List<ResidentLeave> _leaves = [];
    public IReadOnlyCollection<ResidentLeave> Leaves => _leaves.AsReadOnly();

    // EF Core parameterless constructor
    private Resident() { }

    /// <summary>
    /// Creates a new Resident in Registered status.
    /// </summary>
    public static Resident Create(
        string fullName,
        string? email,
        string mobileNumber,
        DateTime dateOfBirth,
        GenderType gender,
        DocumentType governmentIdType,
        string governmentIdNumber,
        string address)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobileNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(governmentIdNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);

        if (fullName.Trim().Length < 3 || fullName.Trim().Length > 150)
            throw new ArgumentException("Full Name must be between 3 and 150 characters.");

        return new Resident
        {
            Id = Guid.NewGuid(),
            FullName = fullName.Trim(),
            Email = email?.Trim(),
            MobileNumber = mobileNumber.Trim(),
            DateOfBirth = dateOfBirth,
            Gender = gender,
            GovernmentIdType = governmentIdType,
            GovernmentIdNumber = governmentIdNumber.Trim(),
            Address = address.Trim(),
            Status = ResidentStatus.Registered
        };
    }

    /// <summary>
    /// Updates resident details.
    /// </summary>
    public void UpdateDetails(
        string fullName,
        string? email,
        string mobileNumber,
        DateTime dateOfBirth,
        GenderType gender,
        DocumentType governmentIdType,
        string governmentIdNumber,
        string address)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobileNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(governmentIdNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);

        if (fullName.Trim().Length < 3 || fullName.Trim().Length > 150)
            throw new ArgumentException("Full Name must be between 3 and 150 characters.");

        FullName = fullName.Trim();
        Email = email?.Trim();
        MobileNumber = mobileNumber.Trim();
        DateOfBirth = dateOfBirth;
        Gender = gender;
        GovernmentIdType = governmentIdType;
        GovernmentIdNumber = governmentIdNumber.Trim();
        Address = address.Trim();
    }

    /// <summary>
    /// Activates the resident during room check-in.
    /// </summary>
    public void CheckIn(Guid bedId, Guid propertyId, DateTime checkInDate)
    {
        if (Status != ResidentStatus.Registered && Status != ResidentStatus.CheckedOut)
            throw new InvalidOperationException($"Cannot check in resident in status {Status}.");

        Status = ResidentStatus.Active;
        _stays.Add(ResidentStay.Create(Id, bedId, propertyId, checkInDate));
    }

    /// <summary>
    /// Adds or updates the resident's emergency contact details.
    /// </summary>
    public void SetEmergencyContact(string name, string relationship, string mobileNumber)
    {
        var existing = _emergencyContacts.FirstOrDefault();
        if (existing is not null)
        {
            existing.Update(name, relationship, mobileNumber);
        }
        else
        {
            _emergencyContacts.Add(ResidentEmergencyContact.Create(Id, name, relationship, mobileNumber));
        }
    }

    /// <summary>
    /// Adds a verification document to the resident.
    /// </summary>
    public void AddDocument(DocumentType documentType, string fileName, string fileUrl)
    {
        _documents.Add(ResidentDocument.Create(Id, documentType, fileName, fileUrl));
    }

    /// <summary>
    /// Deactivates the resident during room check-out.
    /// </summary>
    public void CheckOut()
    {
        if (Status != ResidentStatus.Active && Status != ResidentStatus.OnLeave)
            throw new InvalidOperationException($"Cannot check out resident in status {Status}.");

        Status = ResidentStatus.CheckedOut;
    }

    /// <summary>
    /// Records a leave period and puts the resident on leave.
    /// </summary>
    public void RecordLeave(LeaveType leaveType, DateTime startDate, DateTime endDate, string? reason)
    {
        if (Status != ResidentStatus.Active)
            throw new InvalidOperationException("Only active residents can go on leave.");

        Status = ResidentStatus.OnLeave;
        _leaves.Add(ResidentLeave.Create(Id, leaveType, startDate, endDate, reason));
    }

    /// <summary>
    /// Returns the resident from leave.
    /// </summary>
    public void ReturnFromLeave()
    {
        if (Status != ResidentStatus.OnLeave)
            throw new InvalidOperationException("Resident is not on leave.");

        Status = ResidentStatus.Active;
    }

    /// <summary>
    /// Archives the resident.
    /// </summary>
    public void Archive()
    {
        Status = ResidentStatus.Archived;
    }
}
