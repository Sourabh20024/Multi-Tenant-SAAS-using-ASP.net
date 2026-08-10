using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Entities.Residents;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Booking.Commands;

public sealed record CheckInBookingCommand(Guid Id, DateTime CheckInDate) : IRequest<Result<BookingDto>>;

public sealed class CheckInBookingCommandValidator : AbstractValidator<CheckInBookingCommand>
{
    public CheckInBookingCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Booking ID is required.");

        RuleFor(x => x.CheckInDate)
            .NotEmpty().WithMessage("Check-in date is required.");
    }
}

public sealed class CheckInBookingCommandHandler(
    IBookingRepository bookingRepository,
    IBedRepository bedRepository,
    IResidentRepository residentRepository,
    IPropertyRepository propertyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CheckInBookingCommand, Result<BookingDto>>
{
    public async Task<Result<BookingDto>> Handle(CheckInBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetWithHistoryAsync(request.Id, cancellationToken);
        if (booking == null)
        {
            var existsGlobally = await bookingRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (existsGlobally is not null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this booking is forbidden.");

            return Result<BookingDto>.Failure($"Booking with ID '{request.Id}' was not found.");
        }

        if (booking.Status != BookingStatus.Approved)
            return Result<BookingDto>.Failure("Only approved bookings with a reserved bed can check in.");

        if (!booking.BedId.HasValue)
            return Result<BookingDto>.Failure("This booking does not have a reserved bed.");

        var bed = await bedRepository.GetByIdAsync(booking.BedId.Value, cancellationToken);
        if (bed == null)
            return Result<BookingDto>.Failure($"Bed with ID '{booking.BedId.Value}' was not found.");

        // Check if resident already exists or create new one via repository
        var resident = await residentRepository.GetByMobileAsync(booking.MobileNumber, cancellationToken);

        if (resident != null && resident.Status == ResidentStatus.Active)
        {
            return Result<BookingDto>.Failure($"A resident with mobile number '{booking.MobileNumber}' is already checked in and active.");
        }

        if (resident == null)
        {
            resident = Domain.Entities.Residents.Resident.Create(
                booking.FullName,
                booking.Email,
                booking.MobileNumber,
                dateOfBirth: DateTime.UtcNow.AddYears(-20), // Placeholder
                gender: GenderType.Male, // Default
                governmentIdType: DocumentType.Aadhaar, // Default
                governmentIdNumber: "PENDING_KYC_" + Guid.NewGuid().ToString("N")[..8].ToUpper(), // Default placeholder
                address: "Not Provided (From Booking)");

            residentRepository.Add(resident);
        }

        // Perform Check-in and change statuses
        resident.CheckIn(bed.Id, bed.PropertyId, request.CheckInDate);
        bed.Occupy();
        booking.CheckIn();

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
