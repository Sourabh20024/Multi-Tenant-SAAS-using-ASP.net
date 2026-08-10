using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Billing;

public class InvoiceItem : BaseAuditableEntity
{
    public Guid InvoiceId { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal Amount { get; private set; }
    public int Quantity { get; private set; }
    public InvoiceItemType Type { get; private set; }

    // EF Core constructor
    private InvoiceItem() { }

    public static InvoiceItem Create(
        string description,
        decimal amount,
        int quantity,
        InvoiceItemType type)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (amount < 0)
            throw new ArgumentException("Amount cannot be negative.");
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.");

        return new InvoiceItem
        {
            Id = Guid.NewGuid(),
            Description = description.Trim(),
            Amount = amount,
            Quantity = quantity,
            Type = type
        };
    }
}
