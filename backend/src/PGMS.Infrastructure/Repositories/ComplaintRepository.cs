using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Complaints;
using PGMS.Domain.Enums;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

public sealed class ComplaintRepository(PGMSDbContext dbContext) : IComplaintRepository
{
    public async Task<Complaint?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Complaints
            .Include(c => c.Notes)
            .Include(c => c.Feedback)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<Complaint?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Complaints
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Complaint> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? propertyId = null,
        Guid? residentId = null,
        ComplaintStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Complaints.AsNoTracking();

        if (propertyId.HasValue)
            query = query.Where(c => c.PropertyId == propertyId.Value);

        if (residentId.HasValue)
            query = query.Where(c => c.ResidentId == residentId.Value);

        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(c => c.Feedback)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsWithNumberAsync(string complaintNumber, CancellationToken cancellationToken = default)
        => await dbContext.Complaints
            .AnyAsync(c => c.ComplaintNumber.ToLower() == complaintNumber.ToLower(), cancellationToken);

    public async Task<int> GetCountByStatusAsync(ComplaintStatus status, CancellationToken cancellationToken = default)
        => await dbContext.Complaints
            .CountAsync(c => c.Status == status, cancellationToken);

    public async Task<string> GetNextComplaintNumberAsync(CancellationToken cancellationToken = default)
    {
        var count = await dbContext.Complaints.IgnoreQueryFilters().CountAsync(cancellationToken);
        return $"COM-{(count + 1):D6}";
    }

    public async Task<PGMS.Application.Features.Complaint.Dtos.ComplaintStatsDto> GetStatsAsync(Guid? propertyId, Guid? residentId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Complaints.AsNoTracking();

        if (propertyId.HasValue)
            query = query.Where(c => c.PropertyId == propertyId.Value);

        if (residentId.HasValue)
            query = query.Where(c => c.ResidentId == residentId.Value);

        var list = await query.ToListAsync(cancellationToken);

        var total = list.Count;
        var @new = list.Count(c => c.Status == ComplaintStatus.New);
        var assigned = list.Count(c => c.Status == ComplaintStatus.Assigned);
        var inProgress = list.Count(c => c.Status == ComplaintStatus.InProgress);
        var resolved = list.Count(c => c.Status == ComplaintStatus.Resolved);
        var closed = list.Count(c => c.Status == ComplaintStatus.Closed);
        var escalated = list.Count(c => c.Status == ComplaintStatus.Escalated);
        var critical = list.Count(c => c.Priority == ComplaintPriority.Critical && c.Status != ComplaintStatus.Closed && c.Status != ComplaintStatus.Resolved);

        return new PGMS.Application.Features.Complaint.Dtos.ComplaintStatsDto(
            total,
            @new,
            assigned,
            inProgress,
            resolved,
            closed,
            escalated,
            critical
        );
    }

    public void Add(Complaint complaint)
        => dbContext.Complaints.Add(complaint);
}
