using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Visitors;

/// <summary>
/// Represents a visitor who is registered in the PG Management platform.
/// Maintains visitor identity and blacklist status per tenant.
/// </summary>
public sealed class Visitor : BaseAuditableEntity
{
    public string FullName { get; private set; } = default!;
    public string MobileNumber { get; private set; } = default!;
    public DocumentType GovtIdType { get; private set; }
    public string GovtIdNumber { get; private set; } = default!;
    public bool IsBlacklisted { get; private set; }
    public string? BlacklistReason { get; private set; }

    private readonly List<VisitorVisit> _visits = [];
    public IReadOnlyCollection<VisitorVisit> Visits => _visits.AsReadOnly();

    // EF Core constructor
    private Visitor() { }

    /// <summary>Creates a new Visitor record.</summary>
    public static Visitor Create(
        string fullName,
        string mobileNumber,
        DocumentType govtIdType,
        string govtIdNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(mobileNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(govtIdNumber);

        if (fullName.Trim().Length < 2 || fullName.Trim().Length > 150)
            throw new ArgumentException("Full name must be between 2 and 150 characters.");

        return new Visitor
        {
            Id = Guid.NewGuid(),
            FullName = fullName.Trim(),
            MobileNumber = mobileNumber.Trim(),
            GovtIdType = govtIdType,
            GovtIdNumber = govtIdNumber.Trim(),
            IsBlacklisted = false
        };
    }

    /// <summary>Blacklists this visitor, preventing future check-ins.</summary>
    public void Blacklist(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        IsBlacklisted = true;
        BlacklistReason = reason.Trim();
    }

    /// <summary>Removes this visitor from the blacklist.</summary>
    public void RemoveFromBlacklist()
    {
        IsBlacklisted = false;
        BlacklistReason = null;
    }
}
