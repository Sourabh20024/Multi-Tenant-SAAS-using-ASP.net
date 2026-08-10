using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Booking.Dtos;
using PGMS.Domain.Entities.Bookings;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

public sealed class BookingRepository(PGMSDbContext dbContext) : IBookingRepository
{
    public async Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Bookings
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<Booking?> GetWithHistoryAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Bookings
            .Include(b => b.History)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<BookingDto> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? propertyId = null,
        BookingStatus? status = null,
        string? searchTerm = null,
        bool isWaitlistedOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Bookings.AsQueryable();

        if (propertyId.HasValue)
        {
            query = query.Where(b => b.PropertyId == propertyId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (isWaitlistedOnly)
        {
            query = query.Where(b => b.Status == BookingStatus.Waitlisted);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.ToLower();
            query = query.Where(b => b.FullName.ToLower().Contains(term) ||
                                     b.MobileNumber.Contains(term) ||
                                     (b.Email != null && b.Email.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(b => b.ExpectedCheckInDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var propertyIds = items.Select(b => b.PropertyId).Distinct().ToList();
        var properties = await dbContext.Properties
            .Where(p => propertyIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var bedIds = items.Where(b => b.BedId.HasValue).Select(b => b.BedId!.Value).Distinct().ToList();
        var beds = await dbContext.Beds
            .Include(b => b.Room)
            .Where(b => bedIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, cancellationToken);

        var dtos = items.Select(b =>
        {
            properties.TryGetValue(b.PropertyId, out var propertyName);
            string? roomNumber = null;
            string? bedLabel = null;

            if (b.BedId.HasValue && beds.TryGetValue(b.BedId.Value, out var bed))
            {
                bedLabel = bed.BedLabel;
                roomNumber = bed.Room?.RoomNumber;
            }

            return new BookingDto(
                b.Id,
                b.FullName,
                b.MobileNumber,
                b.Email,
                b.ExpectedCheckInDate,
                b.PropertyId,
                propertyName,
                b.BedId,
                roomNumber,
                bedLabel,
                b.Status,
                b.RejectionReason,
                b.Notes,
                b.WaitlistPriority,
                b.CreatedAt);
        }).ToList();

        return (dtos, totalCount);
    }

    public async Task<bool> HasActiveReservationForBedAsync(Guid bedId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Bookings.AnyAsync(
            b => b.BedId == bedId &&
                 (b.Status == BookingStatus.Approved || b.Status == BookingStatus.Pending),
            cancellationToken);
    }

    public async Task<Booking?> GetNextWaitlistedBookingAsync(Guid propertyId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Bookings
            .Where(b => b.PropertyId == propertyId && b.Status == BookingStatus.Waitlisted)
            .OrderBy(b => b.WaitlistPriority)
            .ThenBy(b => b.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int> GetCountByStatusAsync(BookingStatus status, CancellationToken cancellationToken = default)
    {
        return await dbContext.Bookings.CountAsync(b => b.Status == status, cancellationToken);
    }

    public async Task<int> GetTodayCheckInsCountAsync(CancellationToken cancellationToken = default)
    {
        var todayUtcClipped = DateTime.UtcNow.Date;
        return await dbContext.Bookings.CountAsync(
            b => b.ExpectedCheckInDate.Date == todayUtcClipped && b.Status == BookingStatus.Approved,
            cancellationToken);
    }

    public void Add(Booking booking)
    {
        dbContext.Bookings.Add(booking);
    }

    public async Task<Booking?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Bookings
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
}
