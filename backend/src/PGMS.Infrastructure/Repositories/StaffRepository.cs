using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Staff;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

public sealed class StaffRepository(PGMSDbContext dbContext) : IStaffRepository
{
    // ──────────────────────────────────────────────────────────────────────────
    // PROFILES
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<StaffProfile?> GetProfileByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.StaffProfiles
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<StaffProfile?> GetProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => await dbContext.StaffProfiles
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

    public async Task<(IReadOnlyList<StaffProfile> Items, int TotalCount)> GetPagedProfilesAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.StaffProfiles.AsQueryable();

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void AddProfile(StaffProfile profile)
        => dbContext.StaffProfiles.Add(profile);

    // ──────────────────────────────────────────────────────────────────────────
    // SHIFTS
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<StaffShift?> GetShiftByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.StaffShifts
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<StaffShift> Items, int TotalCount)> GetPagedShiftsAsync(
        int page,
        int pageSize,
        Guid? propertyId = null,
        Guid? staffId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.StaffShifts.AsQueryable();

        if (propertyId.HasValue)
            query = query.Where(x => x.PropertyId == propertyId.Value);

        if (staffId.HasValue)
            query = query.Where(x => x.StaffId == staffId.Value);

        if (fromDate.HasValue)
            query = query.Where(x => x.StartTime >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(x => x.EndTime <= toDate.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.StartTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void AddShift(StaffShift shift)
        => dbContext.StaffShifts.Add(shift);

    public async Task<bool> HasOverlapAsync(
        Guid staffId,
        DateTime start,
        DateTime end,
        Guid? excludeShiftId = null,
        CancellationToken cancellationToken = default)
    {
        // Two intervals overlap if: StartA < EndB AND EndA > StartB
        var query = dbContext.StaffShifts
            .Where(x => x.StaffId == staffId && x.Status != ShiftStatus.Cancelled);

        if (excludeShiftId.HasValue)
            query = query.Where(x => x.Id != excludeShiftId.Value);

        return await query.AnyAsync(x => x.StartTime < end && x.EndTime > start, cancellationToken);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // LEAVES
    // ──────────────────────────────────────────────────────────────────────────
    public async Task<StaffLeave?> GetLeaveByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.StaffLeaves
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<StaffLeave> Items, int TotalCount)> GetPagedLeavesAsync(
        int page,
        int pageSize,
        Guid? staffId = null,
        LeaveApprovalStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.StaffLeaves.AsQueryable();

        if (staffId.HasValue)
            query = query.Where(x => x.StaffId == staffId.Value);

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.StartDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void AddLeave(StaffLeave leave)
        => dbContext.StaffLeaves.Add(leave);
}
