using PGMS.Domain.Common;

namespace PGMS.Domain.Entities.Visitors;

/// <summary>
/// Represents an access pass generated for an approved visitor visit.
/// Contains a PassCode (OTP) for validation by security desk.
/// </summary>
public sealed class VisitorPass : BaseAuditableEntity
{
    public Guid VisitorVisitId { get; private set; }
    public string PassCode { get; private set; } = default!;
    public string? QRCodeUrl { get; private set; }
    public DateTime ExpireAt { get; private set; }
    public bool IsUsed { get; private set; }

    // Navigation
    public VisitorVisit? VisitorVisit { get; private set; }

    // EF Core constructor
    private VisitorPass() { }

    /// <summary>Creates a new VisitorPass with a generated pass code.</summary>
    public static VisitorPass Create(Guid visitorVisitId, DateTime expireAt, string? qrCodeUrl = null)
    {
        if (visitorVisitId == Guid.Empty) throw new ArgumentException("VisitorVisitId is required.");
        if (expireAt <= DateTime.UtcNow)
            throw new ArgumentException("Pass expiry time must be in the future.");

        var passCode = GeneratePassCode();

        return new VisitorPass
        {
            Id = Guid.NewGuid(),
            VisitorVisitId = visitorVisitId,
            PassCode = passCode,
            QRCodeUrl = qrCodeUrl,
            ExpireAt = expireAt,
            IsUsed = false
        };
    }

    /// <summary>Returns true if the pass code is still valid (not used & not expired).</summary>
    public bool IsValid(DateTimeOffset utcNow) => !IsUsed && ExpireAt > utcNow.DateTime;

    /// <summary>Marks the pass as used after successful check-in.</summary>
    public void MarkAsUsed()
    {
        if (IsUsed)
            throw new InvalidOperationException("Pass has already been used.");
        IsUsed = true;
    }

    private static string GeneratePassCode()
    {
        // 6-digit numeric OTP
        return Random.Shared.Next(100000, 999999).ToString();
    }
}
