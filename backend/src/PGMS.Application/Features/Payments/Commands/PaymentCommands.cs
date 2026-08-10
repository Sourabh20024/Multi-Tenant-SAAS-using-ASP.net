using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Billing.Commands;
using PGMS.Application.Features.Billing.Dtos;
using PGMS.Domain.Entities.Payments;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Payments.Commands;

public sealed record RecordPaymentCommand(
    Guid ResidentId,
    decimal Amount,
    PaymentMethod PaymentMethod,
    string? TransactionReference,
    DateTime Date,
    List<RecordPaymentAllocationCommand> Allocations
) : IRequest<Result<PaymentDto>>;

public sealed record RecordPaymentAllocationCommand(
    Guid InvoiceId,
    decimal Amount
);

public sealed class RecordPaymentCommandValidator : AbstractValidator<RecordPaymentCommand>
{
    public RecordPaymentCommandValidator()
    {
        RuleFor(x => x.ResidentId).NotEmpty().WithMessage("Resident ID is required.");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("Payment amount must be greater than zero.");
        RuleFor(x => x.PaymentMethod).IsInEnum().WithMessage("A valid payment method is required.");
        RuleFor(x => x.Date).NotEmpty().WithMessage("Payment date is required.");
        RuleFor(x => x.Allocations).NotEmpty().WithMessage("At least one invoice allocation is required.");
        RuleForEach(x => x.Allocations).ChildRules(alloc =>
        {
            alloc.RuleFor(a => a.InvoiceId).NotEmpty().WithMessage("Invoice ID is required.");
            alloc.RuleFor(a => a.Amount).GreaterThan(0).WithMessage("Allocation amount must be greater than zero.");
        });
    }
}

public sealed class RecordPaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IInvoiceRepository invoiceRepository,
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RecordPaymentCommand, Result<PaymentDto>>
{
    public async Task<Result<PaymentDto>> Handle(RecordPaymentCommand request, CancellationToken cancellationToken)
    {
        var resident = await residentRepository.GetByIdAsync(request.ResidentId, cancellationToken);
        if (resident == null)
        {
            var exists = await residentRepository.GetByIdIgnoreFiltersAsync(request.ResidentId, cancellationToken);
            if (exists != null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");
            return Result<PaymentDto>.Failure($"Resident with ID '{request.ResidentId}' was not found.");
        }

        var totalAllocations = request.Allocations.Sum(a => a.Amount);
        if (totalAllocations > request.Amount)
            return Result<PaymentDto>.Failure("Total allocations cannot exceed the payment amount.");

        var payment = Payment.Create(
            tenantId: null,
            residentId: request.ResidentId,
            amount: request.Amount,
            paymentMethod: request.PaymentMethod,
            transactionReference: request.TransactionReference,
            date: request.Date
        );

        foreach (var allocationDto in request.Allocations)
        {
            var invoice = await invoiceRepository.GetByIdAsync(allocationDto.InvoiceId, cancellationToken);
            if (invoice == null)
            {
                var exists = await invoiceRepository.GetByIdIgnoreFiltersAsync(allocationDto.InvoiceId, cancellationToken);
                if (exists != null)
                    throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this invoice is forbidden.");
                return Result<PaymentDto>.Failure($"Invoice with ID '{allocationDto.InvoiceId}' was not found.");
            }

            if (invoice.ResidentId != request.ResidentId)
                return Result<PaymentDto>.Failure($"Invoice '{invoice.InvoiceNumber}' does not belong to the selected resident.");

            if (invoice.Status != InvoiceStatus.Issued && invoice.Status != InvoiceStatus.PartiallyPaid)
                return Result<PaymentDto>.Failure($"Invoice '{invoice.InvoiceNumber}' is in status '{invoice.Status}' and cannot receive payments.");

            if (allocationDto.Amount > invoice.OutstandingAmount)
                return Result<PaymentDto>.Failure($"Allocation amount '{allocationDto.Amount}' exceeds outstanding invoice amount '{invoice.OutstandingAmount}' on Invoice '{invoice.InvoiceNumber}'.");

            payment.Allocate(invoice.Id, allocationDto.Amount);
            invoice.ApplyPayment(allocationDto.Amount);
        }

        payment.Complete();

        paymentRepository.Add(payment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = MapToDto(payment, resident.FullName, new Dictionary<Guid, string>());
        // load invoice numbers for allocations
        var resolvedAllocations = new List<PaymentAllocationDto>();
        foreach (var alloc in payment.Allocations)
        {
            var invoice = await invoiceRepository.GetByIdAsync(alloc.InvoiceId, cancellationToken);
            resolvedAllocations.Add(new PaymentAllocationDto(
                alloc.Id,
                alloc.InvoiceId,
                invoice?.InvoiceNumber ?? "Unknown",
                alloc.Amount
            ));
        }

        var finalDto = dto with { Allocations = resolvedAllocations };

        return Result<PaymentDto>.Success(finalDto);
    }

    public static PaymentDto MapToDto(Payment payment, string residentName, Dictionary<Guid, string> invoiceNumbers)
    {
        var allocations = payment.Allocations.Select(a => new PaymentAllocationDto(
            a.Id,
            a.InvoiceId,
            invoiceNumbers.GetValueOrDefault(a.InvoiceId, "Unknown"),
            a.Amount
        )).ToList();

        return new PaymentDto(
            payment.Id,
            payment.ResidentId,
            residentName,
            payment.Amount,
            payment.PaymentMethod,
            payment.TransactionReference,
            payment.Status,
            payment.Date,
            allocations,
            payment.CreatedAt
        );
    }
}
