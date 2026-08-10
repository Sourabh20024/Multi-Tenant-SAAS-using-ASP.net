using PGMS.Domain.Common;

namespace PGMS.Domain.Entities;

/// <summary>
/// Refresh token entity — stored hashed, never plaintext.
/// Tied to a specific user and device fingerprint.
/// </summary>
public class RefreshToken : BaseEntity
{
    public string TokenHash { get; private set; } = default!;   // SHA256 hash of actual token
    public Guid UserId { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool IsRevoked { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? DeviceInfo { get; private set; }  // User-Agent / device fingerprint
    public string? IpAddress { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }  // Token rotation chain

    // Navigation
    public ApplicationUser User { get; private set; } = default!;

    private RefreshToken() { }

    public static RefreshToken Create(
        Guid userId,
        string tokenHash,
        DateTime expiresAt,
        string? deviceInfo = null,
        string? ipAddress = null)
    {
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            IsRevoked = false,
            DeviceInfo = deviceInfo,
            IpAddress = ipAddress
        };
    }

    public bool IsActive => !IsRevoked && DateTime.UtcNow < ExpiresAt;

    public void Revoke(string? replacedByTokenHash = null)
    {
        IsRevoked = true;
        RevokedAt = DateTime.UtcNow;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
