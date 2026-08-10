using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Payments;

public class Payment : BaseAuditableEntity, ITenantEntity
{
    private readonly List<PaymentAllocation> _allocations = [];

    public Guid ResidentId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public string? TransactionReference { get; private set; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Initiated;
    public DateTime Date { get; private set; }

    // Navigation
    public IReadOnlyCollection<PaymentAllocation> Allocations => _allocations.AsReadOnly();

    // EF Core constructor
    private Payment() { }

    public static Payment Create(
        Guid? tenantId,
        Guid residentId,
        decimal amount,
        PaymentMethod paymentMethod,
        string? transactionReference,
        DateTime date)
    {
        if (amount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.");

        return new Payment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ResidentId = residentId,
            Amount = amount,
            PaymentMethod = paymentMethod,
            TransactionReference = transactionReference?.Trim(),
            Status = PaymentStatus.Initiated,
            Date = date
        };
    }

    public void Allocate(Guid invoiceId, decimal amount)
    {
        var currentAllocated = _allocations.Sum(a => a.Amount);
        if (currentAllocated + amount > Amount)
            throw new InvalidOperationException($"Cannot allocate {amount} because total allocations would exceed payment amount {Amount}.");

        _allocations.Add(PaymentAllocation.Create(invoiceId, amount));
    }

    public void Complete()
    {
        if (Status != PaymentStatus.Initiated && Status != PaymentStatus.PendingVerification)
            throw new InvalidOperationException($"Cannot complete payment in status {Status}.");

        Status = PaymentStatus.Successful;
    }

    public void Fail()
    {
        if (Status != PaymentStatus.Initiated && Status != PaymentStatus.PendingVerification)
            throw new InvalidOperationException($"Cannot fail payment in status {Status}.");

        Status = PaymentStatus.Failed;
    }

    public void SetPendingVerification()
    {
        if (Status != PaymentStatus.Initiated)
            throw new InvalidOperationException($"Cannot set to PendingVerification from {Status}.");

        Status = PaymentStatus.PendingVerification;
    }

    public void MarkRefunded()
    {
        if (Status != PaymentStatus.Successful)
            throw new InvalidOperationException("Only successful payments can be refunded.");

        Status = PaymentStatus.Refunded;
    }
}
