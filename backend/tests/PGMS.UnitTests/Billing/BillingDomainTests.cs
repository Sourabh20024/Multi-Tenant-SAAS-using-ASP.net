using FluentAssertions;
using PGMS.Domain.Entities.Billing;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Billing;

public sealed class BillingDomainTests
{
    [Fact]
    public void CreateInvoice_WithValidParameters_InitializesCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var residentId = Guid.NewGuid();
        var start = DateTime.Today.AddMonths(-1);
        var end = DateTime.Today;
        var due = DateTime.Today.AddDays(5);

        var invoice = Invoice.Create(tenantId, residentId, "INV-001", start, end, DateTime.Today, due, 50);
        invoice.AddLineItem("Rent item", 1000, 1, InvoiceItemType.Rent);
        invoice.AddLineItem("Utility", 200, 1, InvoiceItemType.Utility);

        invoice.ResidentId.Should().Be(residentId);
        invoice.InvoiceNumber.Should().Be("INV-001");
        invoice.BillingPeriodStart.Should().Be(start);
        invoice.BillingPeriodEnd.Should().Be(end);
        invoice.DueDate.Should().Be(due);
        invoice.TaxAmount.Should().Be(50);
        invoice.SubTotal.Should().Be(1200);
        invoice.TotalAmount.Should().Be(1250);
        invoice.OutstandingAmount.Should().Be(1250);
        invoice.Status.Should().Be(InvoiceStatus.Draft);
    }

    [Fact]
    public void ApproveInvoice_DraftStatus_TransitionsToApproved()
    {
        var invoice = Invoice.Create(Guid.NewGuid(), Guid.NewGuid(), "INV-001", DateTime.Today, DateTime.Today.AddDays(30), DateTime.Today, DateTime.Today.AddDays(5), 0);
        invoice.AddLineItem("Rent", 5000, 1, InvoiceItemType.Rent);

        invoice.Approve();

        invoice.Status.Should().Be(InvoiceStatus.Approved);
    }

    [Fact]
    public void CancelInvoice_ApprovedStatus_TransitionsToCancelled()
    {
        var invoice = Invoice.Create(Guid.NewGuid(), Guid.NewGuid(), "INV-001", DateTime.Today, DateTime.Today.AddDays(30), DateTime.Today, DateTime.Today.AddDays(5), 0);
        invoice.AddLineItem("Rent", 5000, 1, InvoiceItemType.Rent);

        invoice.Cancel();

        invoice.Status.Should().Be(InvoiceStatus.Cancelled);
    }

    [Fact]
    public void ApplyPayment_UnderpaysTotal_TransitionsToPartiallyPaid()
    {
        var invoice = Invoice.Create(Guid.NewGuid(), Guid.NewGuid(), "INV-001", DateTime.Today, DateTime.Today.AddDays(30), DateTime.Today, DateTime.Today.AddDays(5), 0);
        invoice.AddLineItem("Rent", 5000, 1, InvoiceItemType.Rent);

        invoice.Approve();
        invoice.ApplyPayment(3000);

        invoice.Status.Should().Be(InvoiceStatus.PartiallyPaid);
        invoice.OutstandingAmount.Should().Be(2000);
    }

    [Fact]
    public void ApplyPayment_PaysFullOutstanding_TransitionsToPaid()
    {
        var invoice = Invoice.Create(Guid.NewGuid(), Guid.NewGuid(), "INV-001", DateTime.Today, DateTime.Today.AddDays(30), DateTime.Today, DateTime.Today.AddDays(5), 0);
        invoice.AddLineItem("Rent", 5000, 1, InvoiceItemType.Rent);

        invoice.Approve();
        invoice.ApplyPayment(5000);

        invoice.Status.Should().Be(InvoiceStatus.Paid);
        invoice.OutstandingAmount.Should().Be(0);
    }
}
