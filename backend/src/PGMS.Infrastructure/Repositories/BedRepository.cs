using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

/// <summary>EF Core implementation of IBedRepository.</summary>
public sealed class BedRepository(PGMSDbContext dbContext) : IBedRepository
{
    public async Task<Bed?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Beds
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Bed>> GetByRoomAsync(Guid roomId, CancellationToken cancellationToken = default)
        => await dbContext.Beds
            .AsNoTracking()
            .Where(b => b.RoomId == roomId)
            .OrderBy(b => b.BedLabel)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Bed>> GetAvailableByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default)
        => await dbContext.Beds
            .AsNoTracking()
            .Include(b => b.Room)
            .Where(b => b.PropertyId == propertyId && b.Status == BedStatus.Available)
            .OrderBy(b => b.BedLabel)
            .ToListAsync(cancellationToken);

    public async Task<bool> ExistsWithLabelAsync(Guid roomId, string bedLabel, CancellationToken cancellationToken = default)
        => await dbContext.Beds
            .AnyAsync(b => b.RoomId == roomId && b.BedLabel == bedLabel, cancellationToken);

    public void Add(Bed bed)
        => dbContext.Beds.Add(bed);
}
