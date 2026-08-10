using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Resident.Dtos;
using PGMS.Domain.Entities.Residents;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of IResidentRepository.
/// </summary>
public sealed class ResidentRepository(PGMSDbContext dbContext) : IResidentRepository
{
    public async Task<Resident?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Residents
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<Resident?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Residents
            .Include(r => r.Documents)
            .Include(r => r.EmergencyContacts)
            .Include(r => r.Stays)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Resident> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? propertyId = null,
        ResidentStatus? status = null,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Residents.AsQueryable();

        // 1. Search term filter
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.ToLower();
            query = query.Where(r => r.FullName.ToLower().Contains(term) || 
                                     r.MobileNumber.Contains(term) ||
                                     (r.Email != null && r.Email.ToLower().Contains(term)));
        }

        // 2. Status filter
        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        // 3. Property filter (via active ResidentStay)
        if (propertyId.HasValue)
        {
            query = query.Where(r => r.Stays.Any(s => s.PropertyId == propertyId.Value && s.IsActive));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(r => r.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsWithMobileAsync(string mobileNumber, CancellationToken cancellationToken = default)
    {
        var mobile = mobileNumber.Trim();
        return await dbContext.Residents.AnyAsync(r => r.MobileNumber == mobile, cancellationToken);
    }

    public async Task<bool> ExistsWithGovernmentIdAsync(string governmentIdNumber, CancellationToken cancellationToken = default)
    {
        var govId = governmentIdNumber.Trim();
        return await dbContext.Residents.AnyAsync(r => r.GovernmentIdNumber == govId, cancellationToken);
    }

    public async Task<bool> ExistsWithMobileExcludingAsync(string mobileNumber, Guid excludeResidentId, CancellationToken cancellationToken = default)
    {
        var mobile = mobileNumber.Trim();
        return await dbContext.Residents.AnyAsync(r => r.MobileNumber == mobile && r.Id != excludeResidentId, cancellationToken);
    }

    public async Task<bool> ExistsWithGovernmentIdExcludingAsync(string governmentIdNumber, Guid excludeResidentId, CancellationToken cancellationToken = default)
    {
        var govId = governmentIdNumber.Trim();
        return await dbContext.Residents.AnyAsync(r => r.GovernmentIdNumber == govId && r.Id != excludeResidentId, cancellationToken);
    }

    public async Task<IReadOnlyList<ResidentStayDto>> GetStaysHistoryAsync(Guid residentId, CancellationToken cancellationToken = default)
    {
        return await dbContext.ResidentStays
            .AsNoTracking()
            .Where(s => s.ResidentId == residentId)
            .OrderByDescending(s => s.CheckInDate)
            .Select(s => new ResidentStayDto(
                s.Id,
                s.ResidentId,
                s.BedId,
                s.PropertyId,
                dbContext.Properties.Where(p => p.Id == s.PropertyId).Select(p => p.Name).FirstOrDefault() ?? "",
                dbContext.Beds.Where(b => b.Id == s.BedId).Select(b => b.Room!.RoomNumber).FirstOrDefault() ?? "",
                dbContext.Beds.Where(b => b.Id == s.BedId).Select(b => b.BedLabel).FirstOrDefault() ?? "",
                s.CheckInDate,
                s.CheckOutDate,
                s.IsActive,
                dbContext.Users.Where(u => u.TenantId == s.TenantId && u.Role == "PgOwner").Select(u => u.FirstName + " " + u.LastName).FirstOrDefault() ?? ""))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ResidentStayDto>> GetActiveStaysForResidentsAsync(IEnumerable<Guid> residentIds, CancellationToken cancellationToken = default)
    {
        var ids = residentIds.ToList();
        return await dbContext.ResidentStays
            .AsNoTracking()
            .Where(s => ids.Contains(s.ResidentId) && s.IsActive)
            .Select(s => new ResidentStayDto(
                s.Id,
                s.ResidentId,
                s.BedId,
                s.PropertyId,
                dbContext.Properties.Where(p => p.Id == s.PropertyId).Select(p => p.Name).FirstOrDefault() ?? "",
                dbContext.Beds.Where(b => b.Id == s.BedId).Select(b => b.Room!.RoomNumber).FirstOrDefault() ?? "",
                dbContext.Beds.Where(b => b.Id == s.BedId).Select(b => b.BedLabel).FirstOrDefault() ?? "",
                s.CheckInDate,
                s.CheckOutDate,
                s.IsActive,
                dbContext.Users.Where(u => u.TenantId == s.TenantId && u.Role == "PgOwner").Select(u => u.FirstName + " " + u.LastName).FirstOrDefault() ?? ""))
            .ToListAsync(cancellationToken);
    }

    public async Task<Resident?> GetByMobileAsync(string mobileNumber, CancellationToken cancellationToken = default)
        => await dbContext.Residents
            .Include(r => r.Stays)
            .FirstOrDefaultAsync(r => r.MobileNumber == mobileNumber, cancellationToken);

    public void Add(Resident resident)
        => dbContext.Residents.Add(resident);

    public async Task<Resident?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Residents
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<Resident?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normEmail = email.Trim().ToLower();
        return await dbContext.Residents
            .Include(r => r.Stays)
            .FirstOrDefaultAsync(r => r.Email != null && r.Email.ToLower() == normEmail, cancellationToken);
    }
}
