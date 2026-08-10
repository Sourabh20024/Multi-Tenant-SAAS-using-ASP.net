using PGMS.Domain.Entities.Payments;

namespace PGMS.Application.Common.Interfaces;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Payment?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Payment> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        Guid? residentId = null,
        string? status = null,
        CancellationToken cancellationToken = default);
    void Add(Payment payment);
}
