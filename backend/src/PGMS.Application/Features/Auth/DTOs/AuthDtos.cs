namespace PGMS.Application.Features.Auth.DTOs;

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAt,
    UserProfileDto User
);

public sealed record UserProfileDto(
    Guid Id,
    string Email,
    string? FirstName,
    string? LastName,
    string FullName,
    string? PhoneNumber,
    string? ProfilePictureUrl,
    string Role,
    Guid? TenantId,
    bool IsEmailVerified,
    string Status,
    DateTime? LastLoginAt
);
