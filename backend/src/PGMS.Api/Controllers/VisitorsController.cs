using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Visitors.Commands;
using PGMS.Application.Features.Visitors.Dtos;
using PGMS.Application.Features.Visitors.Queries;
using PGMS.Domain.Enums;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

/// <summary>
/// Visitor management controller.
/// Residents can invite guests. Security staff validates passes. PG Owners can blacklist visitors.
/// </summary>
[ApiController]
[Route("api/v1/visitors")]
[Produces("application/json")]
[Authorize]
public sealed class VisitorsController(ISender mediator) : ControllerBase
{
    // ── Visit Queries ─────────────────────────────────────────────────────────

    /// <summary>Get all visitor visits for this tenant (filterable by resident, property, status).</summary>
    [HttpGet("visits")]
    [ProducesResponseType(typeof(ApiResponse<PagedVisitorVisitsDto>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetVisits(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? residentId = null,
        [FromQuery] Guid? propertyId = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        VisitStatus? visitStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<VisitStatus>(status, ignoreCase: true, out var parsed))
            visitStatus = parsed;

        var result = await mediator.Send(new GetVisitorVisitsQuery(page, pageSize, residentId, propertyId, visitStatus), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<PagedVisitorVisitsDto>.Ok(result.Value!, "Visitor visits retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Get a specific visitor visit by ID.</summary>
    [HttpGet("visits/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<VisitorVisitDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetVisitById(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetVisitorVisitByIdQuery(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<VisitorVisitDto>.Ok(result.Value!, "Visit details retrieved."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Security desk lookup: validate a visitor pass code before check-in.</summary>
    [HttpGet("passes/{passCode}")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<VisitorPassDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetPassByCode(string passCode, CancellationToken ct)
    {
        var result = await mediator.Send(new GetPassByCodeQuery(passCode), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<VisitorPassDto>.Ok(result.Value!, "Pass code is valid."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Get the visitor blacklist for this tenant.</summary>
    [HttpGet("blacklist")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<VisitorBlacklistDto>>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetBlacklist(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetBlacklistQuery(page, pageSize), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<IReadOnlyList<VisitorBlacklistDto>>.Ok(result.Value!, "Blacklist retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ── Visit Commands ────────────────────────────────────────────────────────

    /// <summary>Register a new visitor visit (resident invites a guest).</summary>
    [HttpPost("visits")]
    [ProducesResponseType(typeof(ApiResponse<VisitorVisitDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> RegisterVisit([FromBody] RegisterVisitorRequest request, CancellationToken ct)
    {
        var command = new RegisterVisitorCommand(
            request.FullName,
            request.MobileNumber,
            request.GovtIdType,
            request.GovtIdNumber,
            request.ResidentId,
            request.PropertyId,
            request.VisitDate,
            request.Purpose);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetVisitById), new { id = result.Value!.Id }, ApiResponse<VisitorVisitDto>.Ok(result.Value!, "Visit registered successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Approve a visitor visit and generate a pass code (resident or PG Owner).</summary>
    [HttpPost("visits/{id:guid}/approve")]
    [ProducesResponseType(typeof(ApiResponse<VisitorPassDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> ApproveVisit(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new ApproveVisitorCommand(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<VisitorPassDto>.Ok(result.Value!, "Visit approved. Pass code generated."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Reject a visitor visit request.</summary>
    [HttpPost("visits/{id:guid}/reject")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> RejectVisit(Guid id, [FromBody] RejectVisitorRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new RejectVisitorCommand(id, request.Reason), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Visit rejected."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Check in a visitor by pass code (security desk action).</summary>
    [HttpPost("visits/checkin")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<VisitorVisitDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CheckIn([FromBody] CheckInVisitorRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CheckInVisitorCommand(request.PassCode), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<VisitorVisitDto>.Ok(result.Value!, "Visitor checked in successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Check out a visitor (security desk action).</summary>
    [HttpPost("visits/{id:guid}/checkout")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CheckOut(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new CheckOutVisitorCommand(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Visitor checked out successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Blacklist a visitor by their ID (PG Owner or Management only).</summary>
    [HttpPost("{visitorId:guid}/blacklist")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> BlacklistVisitor(Guid visitorId, [FromBody] BlacklistVisitorRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new BlacklistVisitorCommand(visitorId, request.Reason), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Visitor blacklisted successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

// ── Request Models ────────────────────────────────────────────────────────────
public sealed record RegisterVisitorRequest(
    string FullName,
    string MobileNumber,
    DocumentType GovtIdType,
    string GovtIdNumber,
    Guid ResidentId,
    Guid PropertyId,
    DateTime VisitDate,
    string Purpose
);

public sealed record RejectVisitorRequest(string Reason);

public sealed record CheckInVisitorRequest(string PassCode);

public sealed record BlacklistVisitorRequest(string Reason);
