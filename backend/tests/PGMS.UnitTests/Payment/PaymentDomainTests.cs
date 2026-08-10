using FluentAssertions;
using PGMS.Domain.Entities.Payments;
using PGMS.Domain.Enums;

namespace PGMS.UnitTests.Payment;

public sealed class PaymentDomainTests
{
    [Fact]
    public void CreatePayment_WithValidParameters_InitializesCorrectly()
    {
        var tenantId = Guid.NewGuid();
        var residentId = Guid.NewGuid();
        var date = DateTime.Today;

        var payment = PGMS.Domain.Entities.Payments.Payment.Create(
            tenantId, residentId, 1500, PaymentMethod.UPI, "ref_123456", date);

        payment.ResidentId.Should().Be(residentId);
        payment.Amount.Should().Be(1500);
        payment.PaymentMethod.Should().Be(PaymentMethod.UPI);
        payment.TransactionReference.Should().Be("ref_123456");
        payment.Date.Should().Be(date);
        payment.Status.Should().Be(PaymentStatus.Initiated);
        payment.Allocations.Should().BeEmpty();
    }

    [Fact]
    public void Allocate_ValidAmount_AddsAllocation()
    {
        var payment = PGMS.Domain.Entities.Payments.Payment.Create(
            Guid.NewGuid(), Guid.NewGuid(), 2000, PaymentMethod.Cash, null, DateTime.Today);

        var invoiceId = Guid.NewGuid();
        payment.Allocate(invoiceId, 1500);

        payment.Allocations.Should().HaveCount(1);
        var alloc = payment.Allocations.First();
        alloc.InvoiceId.Should().Be(invoiceId);
        alloc.Amount.Should().Be(1500);
    }

    [Fact]
    public void Allocate_ExceedingPaymentTotalAmount_ThrowsInvalidOperationException()
    {
        var payment = PGMS.Domain.Entities.Payments.Payment.Create(
            Guid.NewGuid(), Guid.NewGuid(), 500, PaymentMethod.UPI, null, DateTime.Today);

        var act = () => payment.Allocate(Guid.NewGuid(), 600);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Complete_InitiatedPayment_TransitionsToSuccessful()
    {
        var payment = PGMS.Domain.Entities.Payments.Payment.Create(
            Guid.NewGuid(), Guid.NewGuid(), 1000, PaymentMethod.BankTransfer, null, DateTime.Today);

        payment.Complete();

        payment.Status.Should().Be(PaymentStatus.Successful);
    }
}
