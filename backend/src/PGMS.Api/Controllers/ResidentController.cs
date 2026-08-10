using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Resident.Commands;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Application.Features.Resident.Queries;
using PGMS.Domain.Enums;
using PGMS.Application.Common.Interfaces;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

/// <summary>
/// Manages the resident lifecycle: Registration, Checkout, Stay details, Emergency Contacts and KYC Document Uploads.
/// </summary>
[ApiController]
[Route("api/v1/residents")]
[Produces("application/json")]
[Authorize]
public sealed class ResidentController(ISender mediator, ICurrentUserService currentUser) : ControllerBase
{
    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/residents/me
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Retrieve the current authenticated resident's profile and stays.</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<ResidentDetailDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetMyResidentProfile(CancellationToken ct)
    {
        var userEmail = currentUser.Email;
        if (string.IsNullOrEmpty(userEmail))
            return BadRequest(ApiResponse<object>.Fail("User email context not found."));

        var result = await mediator.Send(new GetResidentByEmailQuery(userEmail), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ResidentDetailDto>.Ok(result.Value!, "Resident details retrieved."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/residents
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Get a paginated, filtered list of residents.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<PagedResidentsResult>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetResidents(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? propertyId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? searchTerm = null,
        CancellationToken ct = default)
    {
        ResidentStatus? residentStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ResidentStatus>(status, ignoreCase: true, out var parsed))
            residentStatus = parsed;

        var result = await mediator.Send(new GetResidentsQuery(page, pageSize, propertyId, residentStatus, searchTerm), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<PagedResidentsResult>.Ok(result.Value!, "Residents retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/residents
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Register a new resident in the system.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<ResidentSummaryDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> RegisterResident([FromBody] RegisterResidentRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<GenderType>(request.Gender, ignoreCase: true, out var gender))
            return BadRequest(ApiResponse<object>.Fail($"Invalid gender: '{request.Gender}'."));

        if (!Enum.TryParse<DocumentType>(request.GovernmentIdType, ignoreCase: true, out var docType))
            return BadRequest(ApiResponse<object>.Fail($"Invalid ID type: '{request.GovernmentIdType}'."));

        var command = new RegisterResidentCommand(
            request.FullName,
            request.Email,
            request.MobileNumber,
            request.DateOfBirth,
            gender,
            docType,
            request.GovernmentIdNumber,
            request.Address);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? StatusCode(201, ApiResponse<ResidentSummaryDto>.Ok(result.Value!, "Resident registered successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/residents/{id}
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Retrieve detailed resident profile information.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<ResidentDetailDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetResidentById(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetResidentByIdQuery(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ResidentDetailDto>.Ok(result.Value!, "Resident details retrieved."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // PUT /api/v1/residents/{id}
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Update resident profile information.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<ResidentSummaryDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> UpdateResident(Guid id, [FromBody] UpdateResidentRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<GenderType>(request.Gender, ignoreCase: true, out var gender))
            return BadRequest(ApiResponse<object>.Fail($"Invalid gender: '{request.Gender}'."));

        if (!Enum.TryParse<DocumentType>(request.GovernmentIdType, ignoreCase: true, out var docType))
            return BadRequest(ApiResponse<object>.Fail($"Invalid ID type: '{request.GovernmentIdType}'."));

        var command = new UpdateResidentCommand(
            id,
            request.FullName,
            request.Email,
            request.MobileNumber,
            request.DateOfBirth,
            gender,
            docType,
            request.GovernmentIdNumber,
            request.Address);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ResidentSummaryDto>.Ok(result.Value!, "Resident profile updated."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/residents/{id}/checkin
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Check-in a resident to an available bed.</summary>
    [HttpPost("{id:guid}/checkin")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<ResidentDetailDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> CheckInResident(Guid id, [FromBody] CheckInResidentRequest request, CancellationToken ct)
    {
        var command = new CheckInResidentCommand(id, request.BedId, request.CheckInDate);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ResidentDetailDto>.Ok(result.Value!, "Check-in completed successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/residents/{id}/checkout
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Check-out a resident, releasing their assigned bed.</summary>
    [HttpPost("{id:guid}/checkout")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<ResidentDetailDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> CheckOutResident(Guid id, [FromBody] CheckOutResidentRequest request, CancellationToken ct)
    {
        var command = new CheckOutResidentCommand(id, request.CheckOutDate);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ResidentDetailDto>.Ok(result.Value!, "Check-out completed successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/residents/{id}/emergency-contact
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Add or update emergency contact / guardian details for a resident.</summary>
    [HttpPost("{id:guid}/emergency-contact")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<ResidentEmergencyContactDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> AddEmergencyContact(Guid id, [FromBody] AddEmergencyContactRequest request, CancellationToken ct)
    {
        var command = new AddEmergencyContactCommand(id, request.Name, request.Relationship, request.MobileNumber);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ResidentEmergencyContactDto>.Ok(result.Value!, "Emergency contact details saved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/residents/{id}/documents
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Upload a KYC / identification document for a resident.</summary>
    [HttpPost("{id:guid}/documents")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<ResidentDocumentDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> UploadDocument(Guid id, [FromBody] UploadResidentDocumentRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<DocumentType>(request.DocumentType, ignoreCase: true, out var docType))
            return BadRequest(ApiResponse<object>.Fail($"Invalid document type: '{request.DocumentType}'."));

        var command = new UploadResidentDocumentCommand(id, docType, request.FileName, request.FileUrl);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ResidentDocumentDto>.Ok(result.Value!, "Document uploaded successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/residents/{id}/leave
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Record a leave period for an active resident.</summary>
    [HttpPost("{id:guid}/leave")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<ResidentDetailDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> RecordLeave(Guid id, [FromBody] RecordLeaveRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<LeaveType>(request.LeaveType, ignoreCase: true, out var leaveType))
            return BadRequest(ApiResponse<object>.Fail($"Invalid leave type: '{request.LeaveType}'."));

        var command = new RecordLeaveCommand(id, leaveType, request.StartDate, request.EndDate, request.Reason);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<ResidentDetailDto>.Ok(result.Value!, "Leave recorded successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// REQUEST MODELS
// ─────────────────────────────────────────────────────────────────────────────

public sealed record RegisterResidentRequest(
    string FullName,
    string? Email,
    string MobileNumber,
    DateTime DateOfBirth,
    string Gender,
    string GovernmentIdType,
    string GovernmentIdNumber,
    string Address);

public sealed record UpdateResidentRequest(
    string FullName,
    string? Email,
    string MobileNumber,
    DateTime DateOfBirth,
    string Gender,
    string GovernmentIdType,
    string GovernmentIdNumber,
    string Address);

public sealed record CheckInResidentRequest(
    Guid BedId,
    DateTime CheckInDate);

public sealed record CheckOutResidentRequest(
    DateTime CheckOutDate);

public sealed record AddEmergencyContactRequest(
    string Name,
    string Relationship,
    string MobileNumber);

public sealed record UploadResidentDocumentRequest(
    string DocumentType,
    string FileName,
    string FileUrl);

public sealed record RecordLeaveRequest(
    string LeaveType,
    DateTime StartDate,
    DateTime EndDate,
    string? Reason);
