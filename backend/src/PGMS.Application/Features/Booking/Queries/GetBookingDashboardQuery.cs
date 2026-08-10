using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Booking.Queries;

public sealed record GetBookingDashboardQuery : IRequest<Result<BookingDashboardDto>>;

public sealed class GetBookingDashboardQueryHandler(
    IBookingRepository bookingRepository)
    : IRequestHandler<GetBookingDashboardQuery, Result<BookingDashboardDto>>
{
    public async Task<Result<BookingDashboardDto>> Handle(GetBookingDashboardQuery request, CancellationToken cancellationToken)
    {
        var pendingCount = await bookingRepository.GetCountByStatusAsync(BookingStatus.Pending, cancellationToken);
        var approvedCount = await bookingRepository.GetCountByStatusAsync(BookingStatus.Approved, cancellationToken);
        var todayCheckInsCount = await bookingRepository.GetTodayCheckInsCountAsync(cancellationToken);
        var waitlistedCount = await bookingRepository.GetCountByStatusAsync(BookingStatus.Waitlisted, cancellationToken);

        var dto = new BookingDashboardDto(
            pendingCount,
            approvedCount,
            todayCheckInsCount,
            waitlistedCount);

        return Result<BookingDashboardDto>.Success(dto);
    }
}
