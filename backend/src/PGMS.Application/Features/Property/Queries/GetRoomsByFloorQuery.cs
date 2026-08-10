using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Queries;

// ─────────────────────────────────────────────────────────────────────────────
// GET ROOMS BY FLOOR
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Returns all rooms on a specific floor with bed occupancy summaries.</summary>
public sealed record GetRoomsByFloorQuery(Guid FloorId) : IRequest<Result<IReadOnlyList<RoomSummaryDto>>>;

public sealed class GetRoomsByFloorQueryHandler(
    IRoomRepository roomRepository)
    : IRequestHandler<GetRoomsByFloorQuery, Result<IReadOnlyList<RoomSummaryDto>>>
{
    public async Task<Result<IReadOnlyList<RoomSummaryDto>>> Handle(GetRoomsByFloorQuery request, CancellationToken cancellationToken)
    {
        var rooms = await roomRepository.GetByFloorAsync(request.FloorId, cancellationToken);

        var dtos = rooms.OrderBy(r => r.RoomNumber).Select(r =>
        {
            var occupiedBeds = r.Beds.Count(b => b.Status == BedStatus.Occupied);
            var bedDtos = r.Beds.Select(b => new BedDto(
                b.Id, b.BedLabel, b.Status, b.IsAvailable, b.RoomId, b.PropertyId, r.RoomNumber)).ToList();

            return new RoomSummaryDto(
                r.Id, r.RoomNumber, r.RoomType, r.Capacity, r.MonthlyRent,
                r.Status, occupiedBeds, r.Capacity - occupiedBeds, bedDtos);
        }).ToList();

        return Result<IReadOnlyList<RoomSummaryDto>>.Success(dtos);
    }
}
