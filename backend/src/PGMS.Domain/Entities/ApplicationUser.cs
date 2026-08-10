using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities;

/// <summary>
/// Core user entity. Custom implementation (no ASP.NET Identity) for full multi-tenant control.
/// TenantId from BaseAuditableEntity enforces row-level tenant isolation.
/// </summary>
public class ApplicationUser : BaseAuditableEntity
{
    public string Email { get; private set; } = default!;
    public string NormalizedEmail { get; private set; } = default!;
    public string UserName { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public string? PhoneNumber { get; private set; }
    public string? ProfilePictureUrl { get; private set; }
    public string? FirstName { get; private set; }
    public string? LastName { get; private set; }

    public UserStatus Status { get; private set; } = UserStatus.Unverified;
    public bool IsEmailVerified { get; private set; }
    public string? EmailVerificationToken { get; private set; }
    public DateTime? EmailVerificationTokenExpiresAt { get; private set; }
    public string? PasswordResetToken { get; private set; }
    public DateTime? PasswordResetTokenExpiresAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public string? LastLoginIp { get; private set; }

    // Role stored as a single string (e.g. "PgOwner", "Staff") — no identity role tables needed
    public string Role { get; private set; } = "Tenant";

    // Navigation
    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    // EF Core constructor
    private ApplicationUser() { }

    public static ApplicationUser Create(
        string email,
        string userName,
        string passwordHash,
        string role,
        Guid? tenantId = null,
        string? firstName = null,
        string? lastName = null,
        string? phoneNumber = null)
    {
        var status = role switch
        {
            "SuperAdmin" => UserStatus.Active,
            "PgOwner" => UserStatus.PendingApproval,
            _ => UserStatus.Unverified
        };

        return new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant().Trim(),
            NormalizedEmail = email.ToUpperInvariant().Trim(),
            UserName = userName.Trim(),
            PasswordHash = passwordHash,
            Role = role,
            TenantId = tenantId,
            FirstName = firstName,
            LastName = lastName,
            PhoneNumber = phoneNumber,
            Status = status,
            IsEmailVerified = role == "SuperAdmin"
        };
    }

    public void SetEmailVerificationToken(string token, DateTime expiresAt)
    {
        EmailVerificationToken = token;
        EmailVerificationTokenExpiresAt = expiresAt;
    }

    public void VerifyEmail()
    {
        IsEmailVerified = true;
        Status = UserStatus.Active;
        EmailVerificationToken = null;
        EmailVerificationTokenExpiresAt = null;
    }

    public void SetPasswordResetToken(string token, DateTime expiresAt)
    {
        PasswordResetToken = token;
        PasswordResetTokenExpiresAt = expiresAt;
    }

    public void ResetPassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
        PasswordResetToken = null;
        PasswordResetTokenExpiresAt = null;
    }

    public void ChangePassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
    }

    public void UpdateProfile(string? firstName, string? lastName, string? phoneNumber, string? profilePictureUrl)
    {
        FirstName = firstName;
        LastName = lastName;
        PhoneNumber = phoneNumber;
        ProfilePictureUrl = profilePictureUrl;
    }

    public void RecordLogin(DateTime loginTime, string? ipAddress)
    {
        LastLoginAt = loginTime;
        LastLoginIp = ipAddress;
        Status = UserStatus.Active;
    }

    public void Activate() => Status = UserStatus.Active;
    public void Deactivate() => Status = UserStatus.Inactive;
    public void Suspend() => Status = UserStatus.Suspended;

    public string FullName => $"{FirstName} {LastName}".Trim();
}
