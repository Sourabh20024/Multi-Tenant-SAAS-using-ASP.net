using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Booking.Commands;

public sealed record ApproveBookingCommand(Guid Id, Guid BedId) : IRequest<Result<BookingDto>>;

public sealed class ApproveBookingCommandHandler(
    IBookingRepository bookingRepository,
    IBedRepository bedRepository,
    IPropertyRepository propertyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ApproveBookingCommand, Result<BookingDto>>
{
    public async Task<Result<BookingDto>> Handle(ApproveBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetWithHistoryAsync(request.Id, cancellationToken);
        if (booking == null)
        {
            var existsGlobally = await bookingRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this booking is forbidden.");

            return Result<BookingDto>.Failure($"Booking with ID '{request.Id}' was not found.");
        }

        if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Waitlisted)
            return Result<BookingDto>.Failure($"Cannot approve booking in its current status: '{booking.Status}'.");

        var bed = await bedRepository.GetByIdAsync(request.BedId, cancellationToken);
        if (bed == null)
            return Result<BookingDto>.Failure($"Bed with ID '{request.BedId}' was not found.");

        if (bed.PropertyId != booking.PropertyId)
            return Result<BookingDto>.Failure("Selected bed does not belong to the booking property.");

        if (!bed.IsAvailable)
            return Result<BookingDto>.Failure($"Bed '{bed.BedLabel}' is currently {bed.Status} and cannot be reserved.");

        // Check if there is already an active/approved booking reserving this bed
        if (await bookingRepository.HasActiveReservationForBedAsync(request.BedId, cancellationToken))
            return Result<BookingDto>.Failure("This bed is already reserved by another active booking request.");

        // Approve and reserve resource
        booking.Approve(request.BedId);
        bed.Reserve();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var property = await propertyRepository.GetByIdAsync(booking.PropertyId, cancellationToken);

        var dto = new BookingDto(
            booking.Id,
            booking.FullName,
            booking.MobileNumber,
            booking.Email,
            booking.ExpectedCheckInDate,
            booking.PropertyId,
            property?.Name,
            booking.BedId,
            bed.Room?.RoomNumber,
            bed.BedLabel,
            booking.Status,
            booking.RejectionReason,
            booking.Notes,
            booking.WaitlistPriority,
            booking.CreatedAt);

        return Result<BookingDto>.Success(dto);
    }
}
