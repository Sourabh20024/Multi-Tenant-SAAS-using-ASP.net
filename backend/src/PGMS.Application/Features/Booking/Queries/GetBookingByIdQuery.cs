using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Booking.Queries;

public sealed record GetBookingByIdQuery(Guid Id) : IRequest<Result<BookingDetailedDto>>;

public sealed record BookingDetailedDto(
    BookingDto Details,
    IReadOnlyList<BookingHistoryDto> History
);

public sealed class GetBookingByIdQueryHandler(
    IBookingRepository bookingRepository,
    IBedRepository bedRepository,
    IPropertyRepository propertyRepository)
    : IRequestHandler<GetBookingByIdQuery, Result<BookingDetailedDto>>
{
    public async Task<Result<BookingDetailedDto>> Handle(GetBookingByIdQuery request, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetWithHistoryAsync(request.Id, cancellationToken);
        if (booking == null)
        {
            var existsGlobally = await bookingRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this booking is forbidden.");

            return Result<BookingDetailedDto>.Failure($"Booking with ID '{request.Id}' was not found.");
        }

        var property = await propertyRepository.GetByIdAsync(booking.PropertyId, cancellationToken);

        string? roomNumber = null;
        string? bedLabel = null;

        if (booking.BedId.HasValue)
        {
            var bed = await bedRepository.GetByIdAsync(booking.BedId.Value, cancellationToken);
            if (bed != null)
            {
                bedLabel = bed.BedLabel;
                roomNumber = bed.Room?.RoomNumber;
            }
        }

        var detailsDto = new BookingDto(
            booking.Id,
            booking.FullName,
            booking.MobileNumber,
            booking.Email,
            booking.ExpectedCheckInDate,
            booking.PropertyId,
            property?.Name,
            booking.BedId,
            roomNumber,
            bedLabel,
            booking.Status,
            booking.RejectionReason,
            booking.Notes,
            booking.WaitlistPriority,
            booking.CreatedAt);

        var historyDtos = booking.History
            .OrderByDescending(h => h.CreatedAt)
            .Select(h => new BookingHistoryDto(h.Id, h.FromStatus, h.ToStatus, h.Notes, h.CreatedAt))
            .ToList();

        return Result<BookingDetailedDto>.Success(new BookingDetailedDto(detailsDto, historyDtos));
    }
}
