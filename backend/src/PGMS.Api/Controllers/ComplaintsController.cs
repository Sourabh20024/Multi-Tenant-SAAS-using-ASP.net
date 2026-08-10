using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Complaint.Commands;
using PGMS.Application.Features.Complaint.Dtos;
using PGMS.Application.Features.Complaint.Queries;
using PGMS.Domain.Enums;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

[ApiController]
[Route("api/v1/complaints")]
[Produces("application/json")]
[Authorize]
public sealed class ComplaintsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedComplaintsResult>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetComplaints(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] Guid? propertyId = null,
        [FromQuery] Guid? residentId = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        ComplaintStatus? complaintStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ComplaintStatus>(status, ignoreCase: true, out var parsed))
            complaintStatus = parsed;

        var result = await mediator.Send(new GetComplaintsPagedQuery(
            page,
            pageSize,
            propertyId,
            residentId,
            complaintStatus), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<PagedComplaintsResult>.Ok(result.Value!, "Complaints retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintStatsDto>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetComplaintDashboard(
        [FromQuery] Guid? propertyId = null,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetComplaintDashboardQuery(propertyId), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ComplaintStatsDto>.Ok(result.Value!, "Complaint statistics retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetComplaintById(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetComplaintByIdQuery(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ComplaintDto>.Ok(result.Value!, "Complaint details retrieved."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ComplaintDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> CreateComplaint([FromBody] CreateComplaintRequest request, CancellationToken ct)
    {
        var command = new CreateComplaintCommand(
            request.Title,
            request.Description,
            request.Category,
            request.PropertyId,
            request.Priority,
            request.ResidentId);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetComplaintById), new { id = result.Value!.Id }, ApiResponse<ComplaintDto>.Ok(result.Value!, "Complaint created successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> AssignComplaint(Guid id, [FromBody] AssignComplaintRequest request, CancellationToken ct)
    {
        var command = new AssignComplaintCommand(id, request.StaffId, request.Priority);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Complaint assigned successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> UpdateComplaintStatus(Guid id, [FromBody] UpdateComplaintStatusRequest request, CancellationToken ct)
    {
        var command = new UpdateComplaintStatusCommand(id, request.Status, request.ResolutionSummary);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(null!, "Complaint status updated successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/notes")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<ComplaintNoteDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> AddComplaintNote(Guid id, [FromBody] AddComplaintNoteRequest request, CancellationToken ct)
    {
        var command = new AddComplaintNoteCommand(id, request.NoteText, request.IsInternalOnly);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ComplaintNoteDto>.Ok(result.Value!, "Note added successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/feedback")]
    [ProducesResponseType(typeof(ApiResponse<ComplaintFeedbackDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> SubmitComplaintFeedback(Guid id, [FromBody] SubmitComplaintFeedbackRequest request, CancellationToken ct)
    {
        var command = new SubmitComplaintFeedbackCommand(id, request.Rating, request.Comments);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ComplaintFeedbackDto>.Ok(result.Value!, "Feedback submitted successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

public sealed record CreateComplaintRequest(
    string Title,
    string Description,
    string Category,
    Guid PropertyId,
    ComplaintPriority Priority,
    Guid? ResidentId
);

public sealed record AssignComplaintRequest(
    Guid StaffId,
    ComplaintPriority Priority
);

public sealed record UpdateComplaintStatusRequest(
    ComplaintStatus Status,
    string? ResolutionSummary
);

public sealed record AddComplaintNoteRequest(
    string NoteText,
    bool IsInternalOnly
);

public sealed record SubmitComplaintFeedbackRequest(
    int Rating,
    string? Comments
);
