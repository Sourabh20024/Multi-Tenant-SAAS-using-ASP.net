using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Properties;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

/// <summary>EF Core implementation of IFloorRepository.</summary>
public sealed class FloorRepository(PGMSDbContext dbContext) : IFloorRepository
{
    public async Task<Floor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Floors
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Floor>> GetByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default)
        => await dbContext.Floors
            .AsNoTracking()
            .Where(f => f.PropertyId == propertyId)
            .OrderBy(f => f.FloorNumber)
            .ToListAsync(cancellationToken);

    public async Task<bool> ExistsWithNumberAsync(Guid propertyId, int floorNumber, CancellationToken cancellationToken = default)
        => await dbContext.Floors
            .AnyAsync(f => f.PropertyId == propertyId && f.FloorNumber == floorNumber, cancellationToken);

    public void Add(Floor floor)
        => dbContext.Floors.Add(floor);
}
