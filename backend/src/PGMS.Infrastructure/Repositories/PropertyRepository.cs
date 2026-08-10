using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

/// <summary>EF Core implementation of IPropertyRepository.</summary>
public sealed class PropertyRepository(PGMSDbContext dbContext) : IPropertyRepository
{
    public async Task<Property?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Properties
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<Property?> GetWithHierarchyAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Properties
            .AsNoTracking()
            .Include(p => p.Floors)
                .ThenInclude(f => f.Rooms)
                    .ThenInclude(r => r.Beds)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Property> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? city = null,
        PropertyStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Properties.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(p => p.City.ToLower().Contains(city.ToLower()));

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(p => p.Floors)
                .ThenInclude(f => f.Rooms)
                    .ThenInclude(r => r.Beds)
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsWithNameAsync(string name, CancellationToken cancellationToken = default)
        => await dbContext.Properties
            .AnyAsync(p => p.Name.ToLower() == name.ToLower(), cancellationToken);

    public void Add(Property property)
        => dbContext.Properties.Add(property);

    public async Task<Property?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Properties
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
}
