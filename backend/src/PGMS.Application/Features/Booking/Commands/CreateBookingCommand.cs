using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Entities.Bookings;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Booking.Commands;

public sealed record CreateBookingCommand(
    string FullName,
    string MobileNumber,
    string? Email,
    DateTime ExpectedCheckInDate,
    Guid PropertyId,
    string? Notes
) : IRequest<Result<BookingDto>>;

public sealed class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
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

public sealed class CreateBookingCommandHandler(
    IBookingRepository bookingRepository,
    IBedRepository bedRepository,
    IPropertyRepository propertyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateBookingCommand, Result<BookingDto>>
{
    public async Task<Result<BookingDto>> Handle(CreateBookingCommand request, CancellationToken cancellationToken)
    {
        var property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);
        if (property == null)
            return Result<BookingDto>.Failure($"Property with ID '{request.PropertyId}' was not found.");

        var availableBeds = await bedRepository.GetAvailableByPropertyAsync(request.PropertyId, cancellationToken);

        var booking = Domain.Entities.Bookings.Booking.Create(
            tenantId: null,
            fullName: request.FullName,
            mobileNumber: request.MobileNumber,
            email: request.Email,
            expectedCheckInDate: request.ExpectedCheckInDate,
            propertyId: request.PropertyId,
            notes: request.Notes);

        if (availableBeds.Count == 0)
        {
            var waitlistedCount = await bookingRepository.GetCountByStatusAsync(BookingStatus.Waitlisted, cancellationToken);
            booking.Waitlist(waitlistedCount + 1);
        }

        bookingRepository.Add(booking);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new BookingDto(
            booking.Id,
            booking.FullName,
            booking.MobileNumber,
            booking.Email,
            booking.ExpectedCheckInDate,
            booking.PropertyId,
            property.Name,
            null,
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
