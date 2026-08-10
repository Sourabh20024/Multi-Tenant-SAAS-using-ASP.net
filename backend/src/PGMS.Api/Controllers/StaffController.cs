using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Staff.Commands;
using PGMS.Application.Features.Staff.Dtos;
using PGMS.Application.Features.Staff.Queries;
using PGMS.Domain.Enums;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

/// <summary>
/// Staff, Shift scheduling, and Leave management controller.
/// Requires management privilege for administrative setup and staff roles for operations.
/// </summary>
[ApiController]
[Route("api/v1/staff")]
[Produces("application/json")]
[Authorize]
public sealed class StaffController(ISender mediator) : ControllerBase
{
    // ──────────────────────────────────────────────────────────────────────────
    // PROFILES
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>Get all staff profiles (Management or Staff Desk).</summary>
    [HttpGet("profiles")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<PagedStaffProfilesDto>), 200)]
    public async Task<IActionResult> GetProfiles(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? isActive = null,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetStaffProfilesQuery(page, pageSize, isActive), ct);
        return result.IsSuccess
            ? Ok(ApiResponse<PagedStaffProfilesDto>.Ok(result.Value!, "Staff profiles retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Create a new staff profile (Management only).</summary>
    [HttpPost("profiles")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<StaffProfileDto>), 201)]
    public async Task<IActionResult> CreateProfile([FromBody] CreateStaffProfileRequest request, CancellationToken ct)
    {
        var command = new CreateStaffProfileCommand(
            request.FirstName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            request.Role,
            request.Specialization);

        var result = await mediator.Send(command, ct);
        return result.IsSuccess
            ? StatusCode(201, ApiResponse<StaffProfileDto>.Ok(result.Value!, "Staff profile created successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Update an existing staff profile (Management only).</summary>
    [HttpPut("profiles/{id:guid}")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<StaffProfileDto>), 200)]
    public async Task<IActionResult> UpdateProfile(Guid id, [FromBody] UpdateStaffProfileRequest request, CancellationToken ct)
    {
        var command = new UpdateStaffProfileCommand(id, request.Role, request.Specialization, request.IsActive);
        var result = await mediator.Send(command, ct);
        return result.IsSuccess
            ? Ok(ApiResponse<StaffProfileDto>.Ok(result.Value!, "Staff profile updated successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // SHIFTS
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>Get all shifts (filterable by property, staff, list range).</summary>
    [HttpGet("shifts")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<PagedStaffShiftsDto>), 200)]
    public async Task<IActionResult> GetShifts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? propertyId = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetStaffShiftsQuery(page, pageSize, propertyId, staffId, fromDate, toDate), ct);
        return result.IsSuccess
            ? Ok(ApiResponse<PagedStaffShiftsDto>.Ok(result.Value!, "Staff shifts retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Schedule a new shift (Management only).</summary>
    [HttpPost("shifts")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<StaffShiftDto>), 201)]
    public async Task<IActionResult> ScheduleShift([FromBody] ScheduleShiftRequest request, CancellationToken ct)
    {
        var command = new ScheduleShiftCommand(
            request.PropertyId,
            request.StaffId,
            request.StartTime,
            request.EndTime,
            request.Notes);

        var result = await mediator.Send(command, ct);
        return result.IsSuccess
            ? StatusCode(201, ApiResponse<StaffShiftDto>.Ok(result.Value!, "Shift scheduled successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Update a shift status (Management or Staff member check-in/updates).</summary>
    [HttpPut("shifts/{id:guid}/status")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<StaffShiftDto>), 200)]
    public async Task<IActionResult> UpdateShiftStatus(Guid id, [FromBody] UpdateShiftStatusRequest request, CancellationToken ct)
    {
        var command = new UpdateShiftStatusCommand(id, request.Status, request.Notes);
        var result = await mediator.Send(command, ct);
        return result.IsSuccess
            ? Ok(ApiResponse<StaffShiftDto>.Ok(result.Value!, "Shift status updated successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // LEAVES
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>Get all leave requests (Management or Staff Desk).</summary>
    [HttpGet("leaves")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<PagedStaffLeavesDto>), 200)]
    public async Task<IActionResult> GetLeaves(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? staffId = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        LeaveApprovalStatus? leaveStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<LeaveApprovalStatus>(status, ignoreCase: true, out var parsed))
            leaveStatus = parsed;

        var result = await mediator.Send(new GetStaffLeavesQuery(page, pageSize, staffId, leaveStatus), ct);
        return result.IsSuccess
            ? Ok(ApiResponse<PagedStaffLeavesDto>.Ok(result.Value!, "Leave requests retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Submit a new leave request (Staff or Management).</summary>
    [HttpPost("leaves")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<StaffLeaveDto>), 201)]
    public async Task<IActionResult> RequestLeave([FromBody] RequestStaffLeaveRequest request, CancellationToken ct)
    {
        var command = new RequestStaffLeaveCommand(request.StaffId, request.StartDate, request.EndDate, request.Reason);
        var result = await mediator.Send(command, ct);
        return result.IsSuccess
            ? StatusCode(201, ApiResponse<StaffLeaveDto>.Ok(result.Value!, "Leave request submitted successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>Approve or reject a leave request (Management only).</summary>
    [HttpPost("leaves/{id:guid}/approve")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<StaffLeaveDto>), 200)]
    public async Task<IActionResult> ApproveLeave(Guid id, [FromBody] ApproveStaffLeaveRequest request, CancellationToken ct)
    {
        var command = new ApproveStaffLeaveCommand(id, request.Approved, request.RejectionReason);
        var result = await mediator.Send(command, ct);
        return result.IsSuccess
            ? Ok(ApiResponse<StaffLeaveDto>.Ok(result.Value!, request.Approved ? "Leave approved." : "Leave rejected."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

// ──────────────────────────────────────────────────────────────────────────
// REQUEST MODELS
// ──────────────────────────────────────────────────────────────────────────

public sealed record CreateStaffProfileRequest(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    StaffRole Role,
    string? Specialization);

public sealed record UpdateStaffProfileRequest(
    StaffRole Role,
    string? Specialization,
    bool IsActive);

public sealed record ScheduleShiftRequest(
    Guid PropertyId,
    Guid StaffId,
    DateTime StartTime,
    DateTime EndTime,
    string? Notes);

public sealed record UpdateShiftStatusRequest(
    ShiftStatus Status,
    string? Notes);

public sealed record RequestStaffLeaveRequest(
    Guid StaffId,
    DateTime StartDate,
    DateTime EndDate,
    string Reason);

public sealed record ApproveStaffLeaveRequest(
    bool Approved,
    string? RejectionReason);
