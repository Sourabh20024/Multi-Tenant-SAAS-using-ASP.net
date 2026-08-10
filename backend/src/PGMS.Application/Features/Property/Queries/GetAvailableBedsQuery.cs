using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Queries;

// ─────────────────────────────────────────────────────────────────────────────
// GET AVAILABLE BEDS
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Returns all available (vacant) beds for a property.
/// Used by the Booking and Resident Management modules to find free beds.
/// </summary>
public sealed record GetAvailableBedsQuery(Guid PropertyId) : IRequest<Result<IReadOnlyList<BedDto>>>;

public sealed class GetAvailableBedsQueryHandler(
    IBedRepository bedRepository)
    : IRequestHandler<GetAvailableBedsQuery, Result<IReadOnlyList<BedDto>>>
{
    public async Task<Result<IReadOnlyList<BedDto>>> Handle(GetAvailableBedsQuery request, CancellationToken cancellationToken)
    {
        var beds = await bedRepository.GetAvailableByPropertyAsync(request.PropertyId, cancellationToken);

        var dtos = beds.Select(b => new BedDto(
            b.Id, b.BedLabel, b.Status, b.IsAvailable, b.RoomId, b.PropertyId, b.Room?.RoomNumber))
            .ToList();

        return Result<IReadOnlyList<BedDto>>.Success(dtos);
    }
}
