using PGMS.Domain.Common;

namespace PGMS.Domain.Entities.Visitors;

/// <summary>
/// Represents a blacklist entry for a visitor.
/// Blacklisted visitors cannot be checked in regardless of pass status.
/// </summary>
public sealed class VisitorBlacklist : BaseAuditableEntity
{
    public string MobileNumber { get; private set; } = default!;
    public string Reason { get; private set; } = default!;
    public bool IsActive { get; private set; } = true;

    // EF Core constructor
    private VisitorBlacklist() { }

    /// <summary>Creates a new blacklist record for a mobile number.</summary>
    public static VisitorBlacklist Create(string mobileNumber, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mobileNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        return new VisitorBlacklist
        {
            Id = Guid.NewGuid(),
            MobileNumber = mobileNumber.Trim(),
            Reason = reason.Trim(),
            IsActive = true
        };
    }

    /// <summary>Deactivates this blacklist entry.</summary>
    public void Deactivate()
    {
        IsActive = false;
    }
}
