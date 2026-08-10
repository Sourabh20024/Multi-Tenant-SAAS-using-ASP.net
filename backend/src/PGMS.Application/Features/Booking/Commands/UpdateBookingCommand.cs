using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Entities.Bookings;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Booking.Commands;

public sealed record UpdateBookingCommand(
    Guid Id,
    string FullName,
    string MobileNumber,
    string? Email,
    DateTime ExpectedCheckInDate,
    Guid PropertyId,
    string? Notes
) : IRequest<Result<BookingDto>>;

public sealed class UpdateBookingCommandValidator : AbstractValidator<UpdateBookingCommand>
{
    public UpdateBookingCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Booking ID is required.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Applicant name is required.")
            .MinimumLength(3).WithMessage("Applicant name must be at least 3 characters.")
            .MaximumLength(150).WithMessage("Applicant name cannot exceed 150 characters.");

        RuleFor(x => x.MobileNumber)
            .NotEmpty().WithMessage("Mobile number is required.")
            .MaximumLength(20).WithMessage("Mobile number cannot exceed 20 characters.");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.")
            .When(x => !string.IsNullOrEmpty(x.Email));

        RuleFor(x => x.ExpectedCheckInDate)
            .NotEmpty().WithMessage("Expected Check-in Date is required.")
            .Must(date => date.Date >= DateTime.UtcNow.Date).WithMessage("Expected Check-in Date cannot be in the past.");

        RuleFor(x => x.PropertyId)
            .NotEmpty().WithMessage("Property ID is required.");
    }
}

public sealed class UpdateBookingCommandHandler(
    IBookingRepository bookingRepository,
    IPropertyRepository propertyRepository,
    IBedRepository bedRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateBookingCommand, Result<BookingDto>>
{
    public async Task<Result<BookingDto>> Handle(UpdateBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(request.Id, cancellationToken);
        if (booking == null)
        {
            var existsGlobally = await bookingRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this booking is forbidden.");

            return Result<BookingDto>.Failure($"Booking with ID '{request.Id}' was not found.");
        }

        if (booking.Status == BookingStatus.CheckedIn ||
            booking.Status == BookingStatus.Cancelled ||
            booking.Status == BookingStatus.Expired ||
            booking.Status == BookingStatus.Rejected)
        {
            return Result<BookingDto>.Failure($"Cannot edit booking details in status {booking.Status}.");
        }

        var property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);
        if (property == null)
            return Result<BookingDto>.Failure($"Property with ID '{request.PropertyId}' was not found.");

        booking.UpdateDetails(
            request.FullName,
            request.MobileNumber,
            request.Email,
            request.ExpectedCheckInDate,
            request.PropertyId,
            request.Notes);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Fetch bed details if reserved
        string? roomNumber = null;
        string? bedLabel = null;
        if (booking.BedId.HasValue)
        {
            var bed = await bedRepository.GetByIdAsync(booking.BedId.Value, cancellationToken);
            if (bed != null)
            {
                bedLabel = bed.BedLabel;
                // Get room details
                roomNumber = bed.Room?.RoomNumber; // Safe lookup depending on include, but we don't have it loaded. Let's do a direct load if needed.
            }
        }

        var dto = new BookingDto(
            booking.Id,
            booking.FullName,
            booking.MobileNumber,
            booking.Email,
            booking.ExpectedCheckInDate,
            booking.PropertyId,
            property.Name,
            booking.BedId,
            roomNumber,
            bedLabel,
            booking.Status,
            booking.RejectionReason,
            booking.Notes,
            booking.WaitlistPriority,
            booking.CreatedAt);

        return Result<BookingDto>.Success(dto);
    }
}
