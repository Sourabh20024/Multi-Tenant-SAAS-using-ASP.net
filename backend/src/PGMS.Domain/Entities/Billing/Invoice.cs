using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Billing;

public class Invoice : BaseAuditableEntity, ITenantEntity
{
    private readonly List<InvoiceItem> _items = [];

    public Guid ResidentId { get; private set; }
    public string InvoiceNumber { get; private set; } = default!;
    public DateTime BillingPeriodStart { get; private set; }
    public DateTime BillingPeriodEnd { get; private set; }
    public DateTime IssueDate { get; private set; }
    public DateTime DueDate { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal OutstandingAmount { get; private set; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Draft;

    // Navigation
    public IReadOnlyCollection<InvoiceItem> Items => _items.AsReadOnly();

    // EF Core constructor
    private Invoice() { }

    public static Invoice Create(
        Guid? tenantId,
        Guid residentId,
        string invoiceNumber,
        DateTime billingPeriodStart,
        DateTime billingPeriodEnd,
        DateTime issueDate,
        DateTime dueDate,
        decimal taxAmount = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(invoiceNumber);
        if (billingPeriodEnd < billingPeriodStart)
            throw new ArgumentException("Billing period end date cannot be before start date.");
        if (dueDate < issueDate)
            throw new ArgumentException("Due date cannot be before issue date.");
        if (taxAmount < 0)
            throw new ArgumentException("Tax amount cannot be negative.");

        return new Invoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ResidentId = residentId,
            InvoiceNumber = invoiceNumber.Trim(),
            BillingPeriodStart = billingPeriodStart,
            BillingPeriodEnd = billingPeriodEnd,
            IssueDate = issueDate,
            DueDate = dueDate,
            TaxAmount = taxAmount,
            Status = InvoiceStatus.Draft
        };
    }

    public void AddLineItem(string description, decimal amount, int quantity, InvoiceItemType type)
    {
        if (Status != InvoiceStatus.Draft)
            throw new InvalidOperationException("Line items can only be added to draft invoices.");

        var item = InvoiceItem.Create(description, amount, quantity, type);
        _items.Add(item);
        RecalculateTotals();
    }

    public void Approve()
    {
        if (Status != InvoiceStatus.Draft)
            throw new InvalidOperationException($"Cannot approve invoice in status {Status}.");

        Status = InvoiceStatus.Approved;
    }

    public void Issue()
    {
        if (Status != InvoiceStatus.Approved)
            throw new InvalidOperationException($"Cannot issue invoice in status {Status}.");

        Status = InvoiceStatus.Issued;
    }

    public void Cancel()
    {
        if (Status == InvoiceStatus.Paid || Status == InvoiceStatus.PartiallyPaid)
            throw new InvalidOperationException("Paid or partially paid invoices cannot be cancelled.");

        Status = InvoiceStatus.Cancelled;
    }

    public void ApplyPayment(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.");
        if (amount > OutstandingAmount)
            throw new ArgumentException($"Payment amount {amount} exceeds outstanding invoice amount {OutstandingAmount}.");

        OutstandingAmount -= amount;

        if (OutstandingAmount == 0)
            Status = InvoiceStatus.Paid;
        else
            Status = InvoiceStatus.PartiallyPaid;
    }

    public void ApplyRefund(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Refund amount must be greater than zero.");
        if (OutstandingAmount + amount > TotalAmount)
            throw new ArgumentException("Refund amount exceeds the payments made towards this invoice.");

        OutstandingAmount += amount;

        if (OutstandingAmount == TotalAmount)
            Status = InvoiceStatus.Issued; // reset back to Issued (unpaid) or PartiallyPaid
        else
            Status = InvoiceStatus.PartiallyPaid;
    }

    private void RecalculateTotals()
    {
        SubTotal = 0;
        foreach (var item in _items)
        {
            if (item.Type == InvoiceItemType.Discount)
            {
                SubTotal -= item.Amount * item.Quantity;
            }
            else
            {
                SubTotal += item.Amount * item.Quantity;
            }
        }

        TotalAmount = SubTotal + TaxAmount;
        if (TotalAmount < 0) TotalAmount = 0;

        OutstandingAmount = TotalAmount;
    }
}
