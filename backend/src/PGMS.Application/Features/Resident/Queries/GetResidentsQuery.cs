using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Resident.Queries;

// ─────────────────────────────────────────────────────────────────────────────
// GET RESIDENTS (PAGED)
// ─────────────────────────────────────────────────────────────────────────────

public sealed record GetResidentsQuery(
    int Page = 1,
    int PageSize = 20,
    Guid? PropertyId = null,
    ResidentStatus? Status = null,
    string? SearchTerm = null
) : IRequest<Result<PagedResidentsResult>>;

public sealed record PagedResidentsResult(
    IReadOnlyList<ResidentSummaryDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);

public sealed class GetResidentsQueryHandler(
    IResidentRepository residentRepository)
    : IRequestHandler<GetResidentsQuery, Result<PagedResidentsResult>>
{
    public async Task<Result<PagedResidentsResult>> Handle(GetResidentsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await residentRepository.GetPagedAsync(
            page, pageSize, request.PropertyId, request.Status, request.SearchTerm, cancellationToken);

        var residentIds = items.Select(r => r.Id).ToList();

        // Query active stays details using repository
        var activeStays = await residentRepository.GetActiveStaysForResidentsAsync(residentIds, cancellationToken);

        var stayMap = activeStays.ToDictionary(s => s.ResidentId);

        var dtos = items.Select(r =>
        {
            stayMap.TryGetValue(r.Id, out var stay);
            return new ResidentSummaryDto(
                r.Id,
                r.FullName,
                r.Email,
                r.MobileNumber,
                r.Status,
                r.CreatedAt,
                stay?.PropertyName,
                stay?.RoomNumber,
                stay?.BedLabel);
        }).ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedResidentsResult>.Success(
            new(dtos, totalCount, page, pageSize, totalPages));
    }
}
