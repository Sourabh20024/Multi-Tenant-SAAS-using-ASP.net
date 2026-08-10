using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Auth.DTOs;
using PGMS.Domain.Entities;
using PGMS.Domain.Entities.Tenants;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;
using PGMS.Shared.Result;
using BCryptNet = BCrypt.Net.BCrypt;
using System.Security.Claims;

namespace PGMS.Infrastructure.Identity;

/// <summary>
/// Core identity service implementation.
/// All user management is done manually (no ASP.NET Identity)
/// for full control over multi-tenant row isolation.
/// </summary>
public sealed class IdentityService(
    PGMSDbContext db,
    ITokenService tokenService,
    IEmailService emailService,
    IDateTimeProvider dateTime,
    IConfiguration configuration,
    ILogger<IdentityService> logger)
    : IIdentityService
{
    private readonly int _refreshTokenExpiryDays =
        configuration.GetSection("Jwt").GetValue<int>("RefreshTokenExpiryDays", 30);

    // ──────────────────────────────────────────────────────────────────────────
    // REGISTER
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result<AuthResponse>> RegisterAsync(
        string email, string password, string firstName, string lastName,
        string phone, string role, Guid? tenantId, CancellationToken ct)
    {
        var exists = await db.Users.AnyAsync(u => u.NormalizedEmail == email.ToUpperInvariant().Trim(), ct);
        if (exists)
            return Result<AuthResponse>.Failure("An account with this email already exists.");

        // Uniqueness check for phone number
        if (!string.IsNullOrWhiteSpace(phone))
        {
            var phoneExists = await db.Users.AnyAsync(u => u.PhoneNumber == phone.Trim(), ct);
            if (phoneExists)
                return Result<AuthResponse>.Failure("An account with this phone number already exists.");
        }

        var passwordHash = BCryptNet.HashPassword(password);
        Guid? assignedTenantId = tenantId;
        if (role == "PgOwner" && !assignedTenantId.HasValue)
        {
            var tenantSlug = $"{firstName.ToLowerInvariant()}-{lastName.ToLowerInvariant()}-{Guid.NewGuid().ToString("N")[..6]}";
            var tenantName = $"{firstName} {lastName}'s Organization";
            
            var tenant = Tenant.Create(tenantName, tenantSlug, email, phone);
            var subscription = Subscription.Create(tenant.Id, PlanType.Trial, dateTime.UtcNow, dateTime.UtcNow.AddDays(30));
            
            db.Tenants.Add(tenant);
            db.Subscriptions.Add(subscription);
            tenant.Activate();
            
            assignedTenantId = tenant.Id;
        }

        var user = ApplicationUser.Create(email, email.Split('@')[0], passwordHash, role, assignedTenantId, firstName, lastName, phone);

        // Email verification token (could be stored in cache/email in future)
        var emailToken = Guid.NewGuid().ToString("N");
        user.SetEmailVerificationToken(emailToken, dateTime.UtcNow.AddHours(24).UtcDateTime);

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        // Generate auth tokens if user is not pending approval
        string accessToken = string.Empty;
        string refreshToken = string.Empty;
        DateTime expiresAt = DateTime.MinValue;

        if (user.Status != UserStatus.PendingApproval)
        {
            var tokens = await CreateAndStoreTokens(user, null, null, ct);
            accessToken = tokens.AccessToken;
            refreshToken = tokens.RefreshToken;
            expiresAt = tokens.ExpiresAt;
        }

        // Fire email (no await — non-blocking)
        _ = emailService.SendAsync(new EmailMessage(
            email, "Verify your email", $"Your verification token: {emailToken}"));

        logger.LogInformation("New user registered. UserId:{UserId} Role:{Role}", user.Id, role);

        return Result<AuthResponse>.Success(BuildAuthResponse(user, accessToken, refreshToken, expiresAt));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // LOGIN
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result<AuthResponse>> LoginAsync(
        string email, string password, string? deviceInfo, string? ipAddress, CancellationToken ct)
    {
        var normalizedEmail = email.ToUpperInvariant().Trim();
        logger.LogWarning("Attempting login for email: {Email}", normalizedEmail);

        // Explicitly bypass query filters just in case Identity queries are failing due to tenant context caching issues
        var user = await db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail && !u.IsDeleted, ct);

        if (user == null)
        {
            logger.LogWarning("Login failed: User not found in DB for email {Email}", normalizedEmail);
            return Result<AuthResponse>.Failure("Invalid email or password.");
        }

        bool isPasswordValid = BCryptNet.Verify(password, user.PasswordHash);
        if (!isPasswordValid)
        {
            logger.LogWarning("Login failed: Password mismatch for user {UserId}", user.Id);
            return Result<AuthResponse>.Failure("Invalid email or password.");
        }

        if (user.Status == UserStatus.PendingApproval)
            return Result<AuthResponse>.Failure("Your account is pending registration approval by a Super Admin.");

        if (user.Status == UserStatus.Inactive)
            return Result<AuthResponse>.Failure("Your account is inactive. Please contact support.");

        if (user.Status == UserStatus.Suspended)
            return Result<AuthResponse>.Failure("Your account has been suspended. Contact support.");

        var (accessToken, refreshToken, expiresAt) = await CreateAndStoreTokens(user, deviceInfo, ipAddress, ct);

        user.RecordLogin(dateTime.UtcNow.UtcDateTime, ipAddress);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("User logged in. UserId:{UserId}", user.Id);

        return Result<AuthResponse>.Success(BuildAuthResponse(user, accessToken, refreshToken, expiresAt));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // REFRESH TOKEN
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result<AuthResponse>> RefreshTokenAsync(
        string accessToken, string refreshToken, string? deviceInfo, string? ipAddress, CancellationToken ct)
    {
        ClaimsPrincipal? principal;
        try
        {
            principal = tokenService.GetPrincipalFromExpiredToken(accessToken);
        }
        catch
        {
            return Result<AuthResponse>.Failure("Invalid access token.");
        }

        var userId = Guid.TryParse(principal.FindFirst("userId")?.Value, out var uid) ? uid : Guid.Empty;
        if (userId == Guid.Empty)
            return Result<AuthResponse>.Failure("Invalid token claims.");

        var tokenHash = tokenService.HashToken(refreshToken);
        var stored = await db.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.UserId == userId, ct);

        if (stored == null || !stored.IsActive)
            return Result<AuthResponse>.Failure("Refresh token is invalid or expired.");

        // Rotate: revoke old, issue new
        var newRefreshToken = tokenService.GenerateRefreshToken();
        var newHash = tokenService.HashToken(newRefreshToken);
        stored.Revoke(newHash);

        var user = stored.User;

        if (user.Status == UserStatus.PendingApproval)
            return Result<AuthResponse>.Failure("Your account is pending registration approval by a Super Admin.");

        if (user.Status == UserStatus.Inactive)
            return Result<AuthResponse>.Failure("Your account is inactive. Please contact support.");

        if (user.Status == UserStatus.Suspended)
            return Result<AuthResponse>.Failure("Your account has been suspended. Contact support.");

        var newAccessToken = tokenService.GenerateAccessToken(user, [user.Role]);
        var expiresAt = DateTime.UtcNow.AddMinutes(
            configuration.GetSection("Jwt").GetValue<int>("AccessTokenExpiryMinutes", 60));

        var newStoredToken = RefreshToken.Create(
            user.Id, newHash, dateTime.UtcNow.AddDays(_refreshTokenExpiryDays).UtcDateTime, deviceInfo, ipAddress);
        db.RefreshTokens.Add(newStoredToken);
        await db.SaveChangesAsync(ct);

        return Result<AuthResponse>.Success(BuildAuthResponse(user, newAccessToken, newRefreshToken, expiresAt));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // REVOKE TOKEN
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result> RevokeTokenAsync(string refreshToken, CancellationToken ct)
    {
        var tokenHash = tokenService.HashToken(refreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

        if (stored == null)
            return Result.Failure("Refresh token not found.");

        if (!stored.IsActive)
            return Result.Success(); // already revoked — idempotent

        stored.Revoke();
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // FORGOT PASSWORD
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result> ForgotPasswordAsync(string email, CancellationToken ct)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.NormalizedEmail == email.ToUpperInvariant().Trim(), ct);

        // Always return success — do not reveal if email exists (security)
        if (user == null) return Result.Success();

        var token = Guid.NewGuid().ToString("N");
        user.SetPasswordResetToken(token, dateTime.UtcNow.AddHours(2).UtcDateTime);
        await db.SaveChangesAsync(ct);

        _ = emailService.SendAsync(new EmailMessage(
            email, "Reset your password", $"Your password reset token: {token}. Expires in 2 hours."));

        return Result.Success();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // RESET PASSWORD
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result> ResetPasswordAsync(string token, string newPassword, CancellationToken ct)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.PasswordResetToken == token, ct);

        if (user == null)
            return Result.Failure("Invalid or expired reset token.");

        if (user.PasswordResetTokenExpiresAt < dateTime.UtcNow)
            return Result.Failure("Password reset token has expired. Request a new one.");

        user.ResetPassword(BCryptNet.HashPassword(newPassword));
        await db.SaveChangesAsync(ct);

        return Result.Success();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // VERIFY EMAIL
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result> VerifyEmailAsync(string token, CancellationToken ct)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.EmailVerificationToken == token, ct);

        if (user == null)
            return Result.Failure("Invalid verification token.");

        if (user.EmailVerificationTokenExpiresAt < dateTime.UtcNow)
            return Result.Failure("Verification token has expired. Request a new one.");

        user.VerifyEmail();
        await db.SaveChangesAsync(ct);

        return Result.Success();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // GET PROFILE
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result<UserProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user == null)
            return Result<UserProfileDto>.Failure("User not found.");

        return Result<UserProfileDto>.Success(MapToProfileDto(user));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // UPDATE PROFILE
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result> UpdateProfileAsync(
        Guid userId, string? firstName, string? lastName,
        string? phoneNumber, string? profilePictureUrl, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user == null)
            return Result.Failure("User not found.");

        // Uniqueness check for phone number when it changes
        if (!string.IsNullOrWhiteSpace(phoneNumber) && phoneNumber.Trim() != user.PhoneNumber)
        {
            var phoneExists = await db.Users.AnyAsync(u => u.PhoneNumber == phoneNumber.Trim() && u.Id != userId, ct);
            if (phoneExists)
                return Result.Failure("An account with this phone number already exists.");
        }

        user.UpdateProfile(firstName, lastName, phoneNumber, profilePictureUrl);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // GET PENDING PG OWNERS
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result<IReadOnlyList<UserProfileDto>>> GetPendingOwnersAsync(CancellationToken ct)
    {
        var pending = await db.Users
            .Where(u => u.Role == "PgOwner" && u.Status == UserStatus.PendingApproval)
            .ToListAsync(ct);

        var dtos = pending.Select(MapToProfileDto).ToList();
        return Result<IReadOnlyList<UserProfileDto>>.Success(dtos);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // APPROVE PG OWNER
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result> ApprovePgOwnerAsync(Guid userId, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user == null)
            return Result.Failure("User not found.");

        if (user.Role != "PgOwner")
            return Result.Failure("User is not a PG Owner.");

        if (user.Status == UserStatus.Active)
            return Result.Success();

        user.Activate();
        await db.SaveChangesAsync(ct);

        return Result.Success();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // CHANGE PASSWORD
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user == null)
            return Result.Failure("User not found.");

        if (!BCryptNet.Verify(currentPassword, user.PasswordHash))
            return Result.Failure("Incorrect current password.");

        var newPasswordHash = BCryptNet.HashPassword(newPassword);
        user.ChangePassword(newPasswordHash);
        await db.SaveChangesAsync(ct);

        return Result.Success();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // PRIVATE HELPERS
    // ──────────────────────────────────────────────────────────────────────────
    private async Task<(string AccessToken, string RefreshToken, DateTime ExpiresAt)> CreateAndStoreTokens(
        ApplicationUser user, string? deviceInfo, string? ipAddress, CancellationToken ct)
    {
        var expiryMinutes = configuration.GetSection("Jwt").GetValue<int>("AccessTokenExpiryMinutes", 60);
        var accessToken = tokenService.GenerateAccessToken(user, [user.Role]);
        var refreshToken = tokenService.GenerateRefreshToken();
        var tokenHash = tokenService.HashToken(refreshToken);
        var expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);

        var stored = RefreshToken.Create(
            user.Id, tokenHash, dateTime.UtcNow.AddDays(_refreshTokenExpiryDays).UtcDateTime, deviceInfo, ipAddress);

        db.RefreshTokens.Add(stored);
        await db.SaveChangesAsync(ct);

        return (accessToken, refreshToken, expiresAt);
    }

    private static AuthResponse BuildAuthResponse(
        ApplicationUser user, string accessToken, string refreshToken, DateTime expiresAt)
            => new(accessToken, refreshToken, expiresAt, MapToProfileDto(user));

    private static UserProfileDto MapToProfileDto(ApplicationUser user) => new(
        user.Id, user.Email, user.FirstName, user.LastName, user.FullName,
        user.PhoneNumber, user.ProfilePictureUrl, user.Role, user.TenantId,
        user.IsEmailVerified, user.Status.ToString(), user.LastLoginAt);
}

