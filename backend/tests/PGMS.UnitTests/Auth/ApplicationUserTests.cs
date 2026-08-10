using FluentAssertions;
using PGMS.Domain.Entities;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Auth;

/// <summary>
/// Unit tests for the ApplicationUser domain entity.
/// These tests verify all domain behaviour without any infrastructure dependencies.
/// </summary>
public sealed class ApplicationUserTests
{
    // ──────────────────────────────────────────────────────────────────────────
    // FACTORY — Create
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public void Create_WithValidInputs_SetsPropertiesCorrectly()
    {
        // Arrange
        const string email = "jane.doe@example.com";
        const string username = "janedoe";
        const string passwordHash = "$2b$12$hashedpassword";
        const string role = "PgOwner";
        var tenantId = Guid.NewGuid();

        // Act
        var user = ApplicationUser.Create(email, username, passwordHash, role, tenantId, "Jane", "Doe", "+911234567890");

        // Assert
        user.Id.Should().NotBe(Guid.Empty);
        user.Email.Should().Be("jane.doe@example.com");
        user.NormalizedEmail.Should().Be("JANE.DOE@EXAMPLE.COM");
        user.UserName.Should().Be("janedoe");
        user.PasswordHash.Should().Be(passwordHash);
        user.Role.Should().Be(role);
        user.TenantId.Should().Be(tenantId);
        user.FirstName.Should().Be("Jane");
        user.LastName.Should().Be("Doe");
        user.PhoneNumber.Should().Be("+911234567890");
        user.Status.Should().Be(UserStatus.PendingApproval);
        user.IsEmailVerified.Should().BeFalse();
    }

    [Fact]
    public void Create_EmailIsNormalized_LowercaseStoredUppercaseNormalized()
    {
        // Arrange / Act
        var user = ApplicationUser.Create("  CAPS@EXAMPLE.COM  ", "caps", "hash", "Tenant");

        // Assert
        user.Email.Should().Be("caps@example.com");
        user.NormalizedEmail.Should().Be("CAPS@EXAMPLE.COM");
    }

    [Fact]
    public void Create_WithoutTenantId_TenantIdIsNull()
    {
        var user = ApplicationUser.Create("user@example.com", "user", "hash", "SuperAdmin");
        user.TenantId.Should().BeNull();
    }

    [Fact]
    public void Create_FullName_ConcatenatesFirstAndLastName()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant", null, "Jane", "Doe");
        user.FullName.Should().Be("Jane Doe");
    }

    [Fact]
    public void Create_FullName_HandlesNullNames()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant");
        user.FullName.Should().BeEmpty();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // EMAIL VERIFICATION
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public void SetEmailVerificationToken_StoresTokenAndExpiry()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant");
        var expiry = DateTime.UtcNow.AddHours(24);

        user.SetEmailVerificationToken("abc123token", expiry);

        user.EmailVerificationToken.Should().Be("abc123token");
        user.EmailVerificationTokenExpiresAt.Should().Be(expiry);
    }

    [Fact]
    public void VerifyEmail_SetsIsEmailVerifiedAndStatusActive()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant");
        user.SetEmailVerificationToken("token", DateTime.UtcNow.AddHours(1));

        user.VerifyEmail();

        user.IsEmailVerified.Should().BeTrue();
        user.Status.Should().Be(UserStatus.Active);
        user.EmailVerificationToken.Should().BeNull();
        user.EmailVerificationTokenExpiresAt.Should().BeNull();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // PASSWORD RESET
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public void SetPasswordResetToken_StoresTokenAndExpiry()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "oldhash", "Tenant");
        var expiry = DateTime.UtcNow.AddHours(2);

        user.SetPasswordResetToken("resettoken", expiry);

        user.PasswordResetToken.Should().Be("resettoken");
        user.PasswordResetTokenExpiresAt.Should().Be(expiry);
    }

    [Fact]
    public void ResetPassword_UpdatesHashAndClearsToken()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "oldhash", "Tenant");
        user.SetPasswordResetToken("resettoken", DateTime.UtcNow.AddHours(2));

        user.ResetPassword("newhash");

        user.PasswordHash.Should().Be("newhash");
        user.PasswordResetToken.Should().BeNull();
        user.PasswordResetTokenExpiresAt.Should().BeNull();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // PROFILE UPDATE
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public void UpdateProfile_UpdatesAllProfileFields()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant", null, "OldFirst", "OldLast", "+0000000000");

        user.UpdateProfile("NewFirst", "NewLast", "+911111111111", "https://cdn.example.com/avatar.jpg");

        user.FirstName.Should().Be("NewFirst");
        user.LastName.Should().Be("NewLast");
        user.PhoneNumber.Should().Be("+911111111111");
        user.ProfilePictureUrl.Should().Be("https://cdn.example.com/avatar.jpg");
    }

    [Fact]
    public void UpdateProfile_WithNulls_ClearsFields()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant", null, "First", "Last", "+911234567890");

        user.UpdateProfile(null, null, null, null);

        user.FirstName.Should().BeNull();
        user.LastName.Should().BeNull();
        user.PhoneNumber.Should().BeNull();
        user.ProfilePictureUrl.Should().BeNull();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // LOGIN RECORDING
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public void RecordLogin_SetsLastLoginAtAndIpAndActivatesAccount()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant");
        var loginTime = DateTime.UtcNow;

        user.RecordLogin(loginTime, "192.168.1.1");

        user.LastLoginAt.Should().Be(loginTime);
        user.LastLoginIp.Should().Be("192.168.1.1");
        user.Status.Should().Be(UserStatus.Active);
    }

    [Fact]
    public void RecordLogin_WithNullIp_DoesNotThrow()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant");
        var act = () => user.RecordLogin(DateTime.UtcNow, null);
        act.Should().NotThrow();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // STATUS TRANSITIONS
    // ──────────────────────────────────────────────────────────────────────────
    [Fact]
    public void Activate_SetsStatusToActive()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant");
        user.Activate();
        user.Status.Should().Be(UserStatus.Active);
    }

    [Fact]
    public void Deactivate_SetsStatusToInactive()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant");
        user.Activate();
        user.Deactivate();
        user.Status.Should().Be(UserStatus.Inactive);
    }

    [Fact]
    public void Suspend_SetsStatusToSuspended()
    {
        var user = ApplicationUser.Create("u@e.com", "u", "h", "Tenant");
        user.Suspend();
        user.Status.Should().Be(UserStatus.Suspended);
    }
}
