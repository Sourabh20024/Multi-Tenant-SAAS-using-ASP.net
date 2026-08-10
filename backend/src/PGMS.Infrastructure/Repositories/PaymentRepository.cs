using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Payments;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

public sealed class PaymentRepository(PGMSDbContext dbContext) : IPaymentRepository
{
    public async Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Payments
            .Include(p => p.Allocations)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<Payment?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Payments
            .IgnoreQueryFilters()
            .Include(p => p.Allocations)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Payment> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? residentId = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Payments.AsNoTracking();

        if (residentId.HasValue)
            query = query.Where(p => p.ResidentId == residentId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(p => p.Status.ToString().ToLower() == status.ToLower());

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(p => p.Date)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Add(Payment payment)
        => dbContext.Payments.Add(payment);
}
