using PGMS.Domain.Entities.Billing;

namespace PGMS.Application.Common.Interfaces;

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Invoice?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Invoice> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? residentId = null,
        string? status = null,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsWithNumberAsync(string invoiceNumber, CancellationToken cancellationToken = default);
    void Add(Invoice invoice);
}
