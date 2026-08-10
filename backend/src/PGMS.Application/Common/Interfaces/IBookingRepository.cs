using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Entities.Bookings;
using PGMS.Domain.Enums;

namespace PGMS.Application.Common.Interfaces;

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Booking?> GetWithHistoryAsync(Guid id, CancellationToken cancellationToken = default);
    
    Task<(IReadOnlyList<BookingDto> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? propertyId = null,
        BookingStatus? status = null,
        string? searchTerm = null,
        bool isWaitlistedOnly = false,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveReservationForBedAsync(Guid bedId, CancellationToken cancellationToken = default);
    
    Task<Booking?> GetNextWaitlistedBookingAsync(Guid propertyId, CancellationToken cancellationToken = default);
    
    Task<int> GetCountByStatusAsync(BookingStatus status, CancellationToken cancellationToken = default);
    Task<int> GetTodayCheckInsCountAsync(CancellationToken cancellationToken = default);

    void Add(Booking booking);

    /// <summary>Returns a booking ignoring global tenant filters. Used for ownership validation.</summary>
    Task<Booking?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default);
}
