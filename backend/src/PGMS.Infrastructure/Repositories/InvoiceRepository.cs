using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Billing;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

public sealed class InvoiceRepository(PGMSDbContext dbContext) : IInvoiceRepository
{
    public async Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Invoices
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<Invoice?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Invoices
            .IgnoreQueryFilters()
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Invoice> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? residentId = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Invoices.AsNoTracking();

        if (residentId.HasValue)
            query = query.Where(i => i.ResidentId == residentId.Value);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(i => i.Status.ToString().ToLower() == status.ToLower());

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(i => i.DueDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> ExistsWithNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default)
        => await dbContext.Invoices
            .AnyAsync(i => i.InvoiceNumber.ToLower() == invoiceNumber.ToLower(), cancellationToken);

    public void Add(Invoice invoice)
        => dbContext.Invoices.Add(invoice);
}
