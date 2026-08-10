using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Property.Commands;
using PGMS.Application.Features.Property.Queries;
using PGMS.Domain.Enums;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

/// <summary>
/// Manages the full Property hierarchy: Properties → Floors → Rooms → Beds.
/// All operations are automatically scoped to the current tenant via JWT.
/// </summary>
[ApiController]
[Route("api/v1/properties")]
[Produces("application/json")]
[Authorize]
public sealed class PropertyController(ISender mediator) : ControllerBase
{
    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/properties
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Get a paginated list of properties for the current tenant.</summary>
    [HttpGet]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetProperties(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? city = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        PropertyStatus? propertyStatus = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<PropertyStatus>(status, ignoreCase: true, out var parsed))
            propertyStatus = parsed;

        var result = await mediator.Send(new GetPropertiesQuery(page, pageSize, city, propertyStatus), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Properties retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/properties
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Create a new property for the current tenant.</summary>
    [HttpPost]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CreateProperty([FromBody] CreatePropertyRequest request, CancellationToken ct)
    {
        var command = new CreatePropertyCommand(
            request.Name,
            request.Address,
            request.City,
            request.State,
            request.PinCode,
            request.TotalFloors,
            request.ContactPhone,
            request.Description);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? StatusCode(201, ApiResponse<object>.Ok(result.Value!, "Property created successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/properties/{id}
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Get full property detail including floors, rooms, and beds.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetPropertyById(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetPropertyByIdQuery(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Property retrieved."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // PUT /api/v1/properties/{id}
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Update property details.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> UpdateProperty(Guid id, [FromBody] UpdatePropertyRequest request, CancellationToken ct)
    {
        var command = new UpdatePropertyCommand(id, request.Name, request.Address, request.City,
            request.State, request.PinCode, request.TotalFloors, request.ContactPhone, request.Description);

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Property updated."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // DELETE /api/v1/properties/{id}  (soft archive)
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Archive (soft-deactivate) a property. No data is deleted.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> ArchiveProperty(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new ArchivePropertyCommand(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Property archived successfully."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/properties/{id}/available-beds
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Get all available (vacant) beds for a property. Used by Booking/Resident modules.</summary>
    [HttpGet("{id:guid}/available-beds")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetAvailableBeds(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetAvailableBedsQuery(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Available beds retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/properties/{id}/floors
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Add a floor to a property.</summary>
    [HttpPost("{id:guid}/floors")]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CreateFloor(Guid id, [FromBody] CreateFloorRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateFloorCommand(id, request.FloorNumber, request.FloorName), ct);

        return result.IsSuccess
            ? StatusCode(201, ApiResponse<object>.Ok(result.Value!, "Floor added."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/properties/{id}/floors/{floorId}/rooms
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Add a room to a floor.</summary>
    [HttpPost("{id:guid}/floors/{floorId:guid}/rooms")]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CreateRoom(Guid id, Guid floorId, [FromBody] CreateRoomRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<RoomType>(request.RoomType, ignoreCase: true, out var roomType))
            return BadRequest(ApiResponse<object>.Fail($"Invalid room type: '{request.RoomType}'."));

        var result = await mediator.Send(
            new CreateRoomCommand(floorId, id, request.RoomNumber, roomType, request.Capacity, request.MonthlyRent, request.Amenities), ct);

        return result.IsSuccess
            ? StatusCode(201, ApiResponse<object>.Ok(result.Value!, "Room added."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // GET /api/v1/properties/{id}/floors/{floorId}/rooms
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Get all rooms on a specific floor.</summary>
    [HttpGet("{id:guid}/floors/{floorId:guid}/rooms")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetRoomsByFloor(Guid id, Guid floorId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetRoomsByFloorQuery(floorId), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Rooms retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // PUT /api/v1/rooms/{roomId}
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Update room configuration (rent, capacity, type, amenities).</summary>
    [HttpPut("rooms/{roomId:guid}")]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> UpdateRoom(Guid roomId, [FromBody] UpdateRoomRequest request, CancellationToken ct)
    {
        if (!Enum.TryParse<RoomType>(request.RoomType, ignoreCase: true, out var roomType))
            return BadRequest(ApiResponse<object>.Fail($"Invalid room type: '{request.RoomType}'."));

        var command = new UpdateRoomCommand(roomId, request.RoomNumber, roomType, request.Capacity, request.MonthlyRent, request.Amenities);
        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Room updated."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    // ─────────────────────────────────────────────────────────────────────
    // POST /api/v1/rooms/{roomId}/beds
    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Add a bed to a room.</summary>
    [HttpPost("rooms/{roomId:guid}/beds")]
    [Authorize(Policy = Policies.RequirePgOwner)]
    [ProducesResponseType(typeof(ApiResponse<object>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CreateBed(Guid roomId, [FromBody] CreateBedRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateBedCommand(roomId, request.PropertyId, request.BedLabel), ct);

        return result.IsSuccess
            ? StatusCode(201, ApiResponse<object>.Ok(result.Value!, "Bed added."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// REQUEST MODELS
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Request model for POST /api/v1/properties</summary>
public sealed record CreatePropertyRequest(
    string Name,
    string Address,
    string City,
    string State,
    string PinCode,
    int TotalFloors,
    string? ContactPhone = null,
    string? Description = null);

/// <summary>Request model for PUT /api/v1/properties/{id}</summary>
public sealed record UpdatePropertyRequest(
    string Name,
    string Address,
    string City,
    string State,
    string PinCode,
    int TotalFloors,
    string? ContactPhone = null,
    string? Description = null);

/// <summary>Request model for POST /api/v1/properties/{id}/floors</summary>
public sealed record CreateFloorRequest(int FloorNumber, string FloorName);

/// <summary>Request model for POST /api/v1/properties/{id}/floors/{floorId}/rooms</summary>
public sealed record CreateRoomRequest(
    string RoomNumber,
    string RoomType,
    int Capacity,
    decimal MonthlyRent,
    string? Amenities = null);

/// <summary>Request model for PUT /api/v1/properties/rooms/{roomId}</summary>
public sealed record UpdateRoomRequest(
    string RoomNumber,
    string RoomType,
    int Capacity,
    decimal MonthlyRent,
    string? Amenities = null);

/// <summary>Request model for POST /api/v1/properties/rooms/{roomId}/beds</summary>
public sealed record CreateBedRequest(Guid PropertyId, string BedLabel);
