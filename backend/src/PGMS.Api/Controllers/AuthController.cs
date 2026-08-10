using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Auth.Commands;
using PGMS.Application.Features.Auth.Queries;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(ISender mediator, ICurrentUserService currentUser) : ControllerBase
{
    // ──────────────────────────────────────────────────────────────────────────
    // POST /api/auth/register
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Register a new user account.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<object>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var command = new RegisterCommand(
            request.Email, request.Password, request.FirstName, request.LastName,
            request.PhoneNumber, request.Role, request.TenantId);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? StatusCode(201, ApiResponse<object>.Ok(result.Value!, "Registration successful."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // POST /api/auth/login
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Authenticate with email and password.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var deviceInfo = Request.Headers.UserAgent.ToString();

        var command = new LoginCommand(request.Email, request.Password, deviceInfo, ipAddress);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Login successful."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // POST /api/auth/refresh
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Exchange an expired access token + refresh token for a new token pair.</summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var deviceInfo = Request.Headers.UserAgent.ToString();

        var command = new RefreshTokenCommand(request.AccessToken, request.RefreshToken, deviceInfo, ipAddress);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Token refreshed."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // POST /api/auth/revoke
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Revoke a refresh token (logout).</summary>
    [HttpPost("revoke")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    public async Task<IActionResult> Revoke([FromBody] RevokeTokenRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new RevokeTokenCommand(request.RefreshToken), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Token revoked."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // POST /api/auth/forgot-password
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Request a password reset email. Always returns 200 to prevent email enumeration.</summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        await mediator.Send(new ForgotPasswordCommand(request.Email), ct);
        // Always 200 — security: never reveal whether the email exists
        return Ok(ApiResponse<object>.Ok(null!, "If an account exists, a reset email has been sent."));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // POST /api/auth/reset-password
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Reset the user's password using a valid reset token.</summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(
            new ResetPasswordCommand(request.Token, request.NewPassword, request.ConfirmPassword), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Password reset successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // GET /api/auth/verify-email
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Verify email address using the token from the verification email.</summary>
    [HttpGet("verify-email")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    public async Task<IActionResult> VerifyEmail([FromQuery] string token, CancellationToken ct)
    {
        var result = await mediator.Send(new VerifyEmailCommand(token), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Email verified successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // GET /api/auth/profile
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Get the authenticated user's profile.</summary>
    [HttpGet("profile")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAccessException("User ID not found in token.");

        var result = await mediator.Send(new GetProfileQuery(userId), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Profile retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // PUT /api/auth/profile
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Update the authenticated user's profile.</summary>
    [HttpPut("profile")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAccessException("User ID not found in token.");

        var result = await mediator.Send(
            new UpdateProfileCommand(userId, request.FirstName, request.LastName,
                request.PhoneNumber, request.ProfilePictureUrl), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Profile updated."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // POST /api/auth/change-password
    // ──────────────────────────────────────────────────────────────────────────
    /// <summary>Change the authenticated user's password.</summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAccessException("User ID not found in token.");

        var result = await mediator.Send(new ChangePasswordCommand(userId, request.CurrentPassword, request.NewPassword), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Password changed successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

// ──────────────────────────────────────────────────────────────────────────────
public sealed record RegisterRequest(
    string Email, string Password, string FirstName, string LastName,
    string PhoneNumber, string Role = "Tenant", Guid? TenantId = null);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string AccessToken, string RefreshToken);

public sealed record RevokeTokenRequest(string RefreshToken);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Token, string NewPassword, string ConfirmPassword);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record UpdateProfileRequest(
    string? FirstName, string? LastName, string? PhoneNumber, string? ProfilePictureUrl);
