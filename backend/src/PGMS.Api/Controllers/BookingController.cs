using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Booking.Commands;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Application.Features.Booking.Queries;
using PGMS.Domain.Enums;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

[ApiController]
[Route("api/v1/bookings")]
[Produces("application/json")]
[Authorize]
public sealed class BookingController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<PagedBookingsResult>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetBookings(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] Guid? propertyId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? searchTerm = null,
        [FromQuery] bool isWaitlistedOnly = false,
        CancellationToken ct = default)
    {
        BookingStatus? bookingStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var parsed))
            bookingStatus = parsed;

        var result = await mediator.Send(new GetBookingsQuery(
            page,
            pageSize,
            propertyId,
            bookingStatus,
            searchTerm,
            isWaitlistedOnly), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<PagedBookingsResult>.Ok(result.Value!, "Bookings retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpGet("dashboard")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<BookingDashboardDto>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetBookingDashboard(CancellationToken ct)
    {
        var result = await mediator.Send(new GetBookingDashboardQuery(), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<BookingDashboardDto>.Ok(result.Value!, "Booking dashboard stats retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<BookingDetailedDto>), 205)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetBookingById(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetBookingByIdQuery(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<BookingDetailedDto>.Ok(result.Value!, "Booking retrieved."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest request, CancellationToken ct)
    {
        var command = new CreateBookingCommand(
            request.FullName,
            request.MobileNumber,
            request.Email,
            request.ExpectedCheckInDate,
            request.PropertyId,
            request.Notes);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetBookingById), new { id = result.Value!.Id }, ApiResponse<BookingDto>.Ok(result.Value!, "Booking created successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> UpdateBooking(Guid id, [FromBody] UpdateBookingRequest request, CancellationToken ct)
    {
        var command = new UpdateBookingCommand(
            id,
            request.FullName,
            request.MobileNumber,
            request.Email,
            request.ExpectedCheckInDate,
            request.PropertyId,
            request.Notes);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<BookingDto>.Ok(result.Value!, "Booking updated successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> ApproveBooking(Guid id, [FromBody] ApproveBookingRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new ApproveBookingCommand(id, request.BedId), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<BookingDto>.Ok(result.Value!, "Booking approved successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> RejectBooking(Guid id, [FromBody] RejectBookingRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new RejectBookingCommand(id, request.RejectionReason), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<BookingDto>.Ok(result.Value!, "Booking rejected successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CancelBooking(Guid id, [FromBody] CancelBookingRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CancelBookingCommand(id, request.Reason), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<BookingDto>.Ok(result.Value!, "Booking cancelled successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/checkin")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<BookingDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CheckInBooking(Guid id, [FromBody] CheckInBookingRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CheckInBookingCommand(id, request.CheckInDate), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<BookingDto>.Ok(result.Value!, "Check-in from booking completed successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

public sealed record CreateBookingRequest(
    string FullName,
    string MobileNumber,
    string? Email,
    DateTime ExpectedCheckInDate,
    Guid PropertyId,
    string? Notes
);

public sealed record UpdateBookingRequest(
    string FullName,
    string MobileNumber,
    string? Email,
    DateTime ExpectedCheckInDate,
    Guid PropertyId,
    string? Notes
);

public sealed record ApproveBookingRequest(Guid BedId);
public sealed record RejectBookingRequest(string RejectionReason);
public sealed record CancelBookingRequest(string? Reason);
public sealed record CheckInBookingRequest(DateTime CheckInDate);
