using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Booking.Commands;

public sealed record CancelBookingCommand(Guid Id, string? Reason) : IRequest<Result<BookingDto>>;

public sealed class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Booking ID is required.");

        RuleFor(x => x.Reason)
            .MaximumLength(250).WithMessage("Cancel reason cannot exceed 250 characters.");
    }
}

public sealed class CancelBookingCommandHandler(
    IBookingRepository bookingRepository,
    IBedRepository bedRepository,
    IPropertyRepository propertyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CancelBookingCommand, Result<BookingDto>>
{
    public async Task<Result<BookingDto>> Handle(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetWithHistoryAsync(request.Id, cancellationToken);
        if (booking == null)
        {
            var existsGlobally = await bookingRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this booking is forbidden.");

            return Result<BookingDto>.Failure($"Booking with ID '{request.Id}' was not found.");
        }

        if (booking.Status != BookingStatus.Pending &&
            booking.Status != BookingStatus.Waitlisted &&
            booking.Status != BookingStatus.Approved)
        {
            return Result<BookingDto>.Failure($"Cannot cancel booking in its current status: '{booking.Status}'.");
        }

        // Release reserved bed if any
        if (booking.BedId.HasValue)
        {
            var bed = await bedRepository.GetByIdAsync(booking.BedId.Value, cancellationToken);
            if (bed != null && bed.Status == BedStatus.Reserved)
            {
                // check if another waitlisted request can be promoted to this bed.
                var nextWaitlisted = await bookingRepository.GetNextWaitlistedBookingAsync(booking.PropertyId, cancellationToken);
                if (nextWaitlisted != null)
                {
                    nextWaitlisted.Approve(bed.Id);
                }
                else
                {
                    bed.Release();
                }
            }
        }

        booking.Cancel(request.Reason);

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
            null,
            null,
            booking.Status,
            booking.RejectionReason,
            booking.Notes,
            booking.WaitlistPriority,
            booking.CreatedAt);

        return Result<BookingDto>.Success(dto);
    }
}
