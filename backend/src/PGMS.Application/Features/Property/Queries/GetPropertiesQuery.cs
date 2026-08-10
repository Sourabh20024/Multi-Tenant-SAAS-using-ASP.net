using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Property.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Property.Queries;

// ─────────────────────────────────────────────────────────────────────────────
// GET PROPERTIES (PAGED)
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Returns a paginated list of properties for the current tenant.</summary>
public sealed record GetPropertiesQuery(
    int Page = 1,
    int PageSize = 20,
    string? City = null,
    PropertyStatus? Status = null
) : IRequest<Result<PagedPropertiesResult>>;

/// <summary>Encapsulates a paged property list result.</summary>
public sealed record PagedPropertiesResult(
    IReadOnlyList<PropertySummaryDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);

public sealed class GetPropertiesQueryHandler(
    IPropertyRepository propertyRepository)
    : IRequestHandler<GetPropertiesQuery, Result<PagedPropertiesResult>>
{
    public async Task<Result<PagedPropertiesResult>> Handle(GetPropertiesQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await propertyRepository.GetPagedAsync(
            page, pageSize, request.City, request.Status, cancellationToken);

        var dtos = items.Select(p =>
        {
            var beds = p.Floors.SelectMany(f => f.Rooms).SelectMany(r => r.Beds).ToList();
            var totalBeds = beds.Count;
            var occupiedBeds = beds.Count(b => b.Status == BedStatus.Occupied);

            return new PropertySummaryDto(
                p.Id, p.Name, p.City, p.State, p.TotalFloors, p.Status, p.IsActive, p.CreatedAt,
                occupiedBeds, totalBeds);
        }).ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedPropertiesResult>.Success(
            new(dtos, totalCount, page, pageSize, totalPages));
    }
}
