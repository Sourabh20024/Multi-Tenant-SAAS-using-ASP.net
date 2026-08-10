using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Tenants.Commands;
using PGMS.Application.Features.Tenants.Queries.GetCurrentTenant;
using PGMS.Application.Features.Tenants.Queries.GetTenantSubscription;
using PGMS.Domain.Enums;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

/// <summary>
/// Manages tenant lifecycle, settings, and subscription information.
/// </summary>
[ApiController]
[Route("api/v1/tenants")]
[Produces("application/json")]
[Authorize]
public sealed class TenantController(ISender mediator) : ControllerBase
{
    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/tenants
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>
    /// Create a new tenant account. SuperAdmin only.
    /// Automatically creates an initial Subscription and activates the tenant.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Policies.RequireSuperAdmin)]
    [ProducesResponseType(typeof(ApiResponse<object>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CreateTenant([FromBody] CreateTenantRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<PlanType>(request.PlanType, ignoreCase: true, out var planType))
            return BadRequest(ApiResponse<object>.Fail($"Invalid plan type: '{request.PlanType}'. Valid values: Trial, Starter, Professional, Enterprise."));

        var command = new CreateTenantCommand(
            request.Name,
            request.Slug,
            request.ContactEmail,
            planType,
            request.ContactPhone);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? StatusCode(201, ApiResponse<object>.Ok(result.Value!, "Tenant created successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/tenants/me
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>
    /// Get the currently authenticated user's tenant profile.
    /// TenantId is resolved from the JWT — never from query parameters.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetCurrentTenant(CancellationToken ct)
    {
        var result = await mediator.Send(new GetCurrentTenantQuery(), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Tenant retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // PUT /api/v1/tenants/settings
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>
    /// Update tenant profile settings. PgOwner or SuperAdmin only. Slug is immutable.
    /// </summary>
    [HttpPut("settings")]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> UpdateSettings([FromBody] UpdateTenantSettingsRequest request, CancellationToken ct)
    {
        var command = new UpdateTenantSettingsCommand(
            request.Name,
            request.TimeZone,
            request.CurrencyCode,
            request.ContactPhone,
            request.LogoUrl);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Settings updated."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/tenants/subscription
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>
    /// Get the subscription details for the current tenant.
    /// </summary>
    [HttpGet("subscription")]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetSubscription(CancellationToken ct)
    {
        var result = await mediator.Send(new GetTenantSubscriptionQuery(), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Subscription retrieved."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// REQUEST MODELS
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Request model for POST /api/v1/tenants</summary>
public sealed record CreateTenantRequest(
    string Name,
    string Slug,
    string ContactEmail,
    string PlanType,
    string? ContactPhone = null);

/// <summary>Request model for PUT /api/v1/tenants/settings</summary>
public sealed record UpdateTenantSettingsRequest(
    string Name,
    string TimeZone,
    string CurrencyCode,
    string? ContactPhone = null,
    string? LogoUrl = null);
