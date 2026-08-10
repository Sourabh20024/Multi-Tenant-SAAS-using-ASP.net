using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

/// <summary>EF Core implementation of IRoomRepository.</summary>
public sealed class RoomRepository(PGMSDbContext dbContext) : IRoomRepository
{
    public async Task<Room?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.Beds)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Room>> GetByFloorAsync(Guid floorId, CancellationToken cancellationToken = default)
        => await dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.Beds)
            .Where(r => r.FloorId == floorId)
            .OrderBy(r => r.RoomNumber)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Room>> GetByPropertyAsync(Guid propertyId, bool availableOnly = false, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Rooms
            .AsNoTracking()
            .Include(r => r.Beds)
            .Where(r => r.PropertyId == propertyId);

        if (availableOnly)
            query = query.Where(r => r.Status == RoomStatus.Available || r.Status == RoomStatus.PartiallyOccupied);

        return await query.OrderBy(r => r.RoomNumber).ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsWithNumberAsync(Guid floorId, string roomNumber, CancellationToken cancellationToken = default)
        => await dbContext.Rooms
            .AnyAsync(r => r.FloorId == floorId && r.RoomNumber == roomNumber, cancellationToken);

    public void Add(Room room)
        => dbContext.Rooms.Add(room);
}
