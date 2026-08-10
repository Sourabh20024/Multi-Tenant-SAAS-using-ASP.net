using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Visitors;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

public sealed class VisitorRepository(PGMSDbContext dbContext) : IVisitorRepository
{
    // ── Visitor ───────────────────────────────────────────────────────────────
    public async Task<Visitor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Visitors
            .Include(v => v.Visits)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public async Task<Visitor?> GetVisitorByMobileAsync(string mobileNumber, CancellationToken cancellationToken = default)
        => await dbContext.Visitors
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.MobileNumber == mobileNumber, cancellationToken);

    public async Task<(IReadOnlyList<Visitor> Items, int TotalCount)> GetPagedVisitorsAsync(
        int page,
        int pageSize,
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Visitors.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(v => v.FullName.Contains(searchTerm) || v.MobileNumber.Contains(searchTerm));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(v => v.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public void AddVisitor(Visitor visitor) => dbContext.Visitors.Add(visitor);

    // ── Blacklist ─────────────────────────────────────────────────────────────
    public async Task<VisitorBlacklist?> GetBlacklistByMobileAsync(string mobileNumber, CancellationToken cancellationToken = default)
        => await dbContext.VisitorBlacklists
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.MobileNumber == mobileNumber && b.IsActive, cancellationToken);

    public async Task<(IReadOnlyList<VisitorBlacklist> Items, int TotalCount)> GetPagedBlacklistAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.VisitorBlacklists.AsNoTracking();
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public void AddBlacklist(VisitorBlacklist entry) => dbContext.VisitorBlacklists.Add(entry);

    // ── Visit ─────────────────────────────────────────────────────────────────
    public async Task<VisitorVisit?> GetVisitByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.VisitorVisits
            .Include(v => v.Visitor)
            .Include(v => v.Pass)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<VisitorVisit> Items, int TotalCount)> GetPagedVisitsAsync(
        int page,
        int pageSize,
        Guid? residentId = null,
        Guid? propertyId = null,
        VisitStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.VisitorVisits.AsNoTracking();

        if (residentId.HasValue)
            query = query.Where(v => v.ResidentId == residentId.Value);

        if (propertyId.HasValue)
            query = query.Where(v => v.PropertyId == propertyId.Value);

        if (status.HasValue)
            query = query.Where(v => v.Status == status.Value);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(v => v.VisitDate)
            .ThenByDescending(v => v.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public void AddVisit(VisitorVisit visit) => dbContext.VisitorVisits.Add(visit);

    // ── Pass ──────────────────────────────────────────────────────────────────
    public async Task<VisitorPass?> GetPassByCodeAsync(string passCode, CancellationToken cancellationToken = default)
        => await dbContext.VisitorPasses
            .FirstOrDefaultAsync(p => p.PassCode == passCode, cancellationToken);

    public async Task<VisitorPass?> GetPassByVisitIdAsync(Guid visitId, CancellationToken cancellationToken = default)
        => await dbContext.VisitorPasses
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.VisitorVisitId == visitId, cancellationToken);

    public void AddPass(VisitorPass pass) => dbContext.VisitorPasses.Add(pass);
}
