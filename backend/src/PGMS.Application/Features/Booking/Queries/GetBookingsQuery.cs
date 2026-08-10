using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Booking.Queries;

public sealed record GetBookingsQuery(
    int Page = 1,
    int PageSize = 25,
    Guid? PropertyId = null,
    BookingStatus? Status = null,
    string? SearchTerm = null,
    bool IsWaitlistedOnly = false
) : IRequest<Result<PagedBookingsResult>>;

public sealed record PagedBookingsResult(
    IReadOnlyList<BookingDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

public sealed class GetBookingsQueryHandler(
    IBookingRepository bookingRepository)
    : IRequestHandler<GetBookingsQuery, Result<PagedBookingsResult>>
{
    public async Task<Result<PagedBookingsResult>> Handle(GetBookingsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await bookingRepository.GetPagedAsync(
            page,
            pageSize,
            request.PropertyId,
            request.Status,
            request.SearchTerm,
            request.IsWaitlistedOnly,
            cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedBookingsResult>.Success(
            new PagedBookingsResult(items, totalCount, page, pageSize, totalPages));
    }
}
