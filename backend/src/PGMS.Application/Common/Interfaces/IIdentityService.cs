using PGMS.Application.Features.Auth.DTOs;
using PGMS.Shared.Result;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// High-level identity operations service interface.
/// Each method maps to one use-case (command/query).
/// </summary>
public interface IIdentityService
{
    Task<Result<AuthResponse>> RegisterAsync(
        string email, string password, string firstName, string lastName,
        string phone, string role, Guid? tenantId, CancellationToken ct = default);

    Task<Result<AuthResponse>> LoginAsync(
        string email, string password, string? deviceInfo, string? ipAddress, CancellationToken ct = default);

    Task<Result<AuthResponse>> RefreshTokenAsync(
        string accessToken, string refreshToken, string? deviceInfo, string? ipAddress, CancellationToken ct = default);

    Task<Result> RevokeTokenAsync(string refreshToken, CancellationToken ct = default);

    Task<Result> ForgotPasswordAsync(string email, CancellationToken ct = default);

    Task<Result> ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default);

    Task<Result> VerifyEmailAsync(string token, CancellationToken ct = default);

    Task<Result<UserProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct = default);

    Task<Result> UpdateProfileAsync(
        Guid userId, string? firstName, string? lastName,
        string? phoneNumber, string? profilePictureUrl, CancellationToken ct = default);

    Task<Result<IReadOnlyList<UserProfileDto>>> GetPendingOwnersAsync(CancellationToken ct = default);

    Task<Result> ApprovePgOwnerAsync(Guid userId, CancellationToken ct = default);

    Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default);
}
