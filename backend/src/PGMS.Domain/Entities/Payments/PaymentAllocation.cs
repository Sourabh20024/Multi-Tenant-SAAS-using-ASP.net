using PGMS.Domain.Common;

namespace PGMS.Domain.Entities.Payments;

public class PaymentAllocation : BaseAuditableEntity
{
    public Guid PaymentId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public decimal Amount { get; private set; }

    // EF Core constructor
    private PaymentAllocation() { }

    public static PaymentAllocation Create(Guid invoiceId, decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Allocation amount must be greater than zero.");

        return new PaymentAllocation
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoiceId,
            Amount = amount
        };
    }
}
