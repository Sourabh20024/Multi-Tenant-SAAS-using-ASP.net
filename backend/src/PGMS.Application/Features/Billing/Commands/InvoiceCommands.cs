using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Billing.Dtos;
using PGMS.Domain.Entities.Billing;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Billing.Commands;

public sealed record CreateManualInvoiceCommand(
    Guid ResidentId,
    DateTime BillingPeriodStart,
    DateTime BillingPeriodEnd,
    DateTime IssueDate,
    DateTime DueDate,
    decimal TaxAmount,
    List<CreateInvoiceItemCommand> Items
) : IRequest<Result<InvoiceDto>>;

public sealed record CreateInvoiceItemCommand(
    string Description,
    decimal Amount,
    int Quantity,
    InvoiceItemType Type
);

public sealed class CreateManualInvoiceCommandValidator : AbstractValidator<CreateManualInvoiceCommand>
{
    public CreateManualInvoiceCommandValidator()
    {
        RuleFor(x => x.ResidentId).NotEmpty().WithMessage("Resident ID is required.");
        RuleFor(x => x.IssueDate).NotEmpty().WithMessage("Issue date is required.");
        RuleFor(x => x.DueDate).NotEmpty().WithMessage("Due date is required.")
            .Must((cmd, dueDate) => dueDate.Date >= cmd.IssueDate.Date).WithMessage("Due date cannot be before issue date.");
        RuleFor(x => x.BillingPeriodEnd)
            .Must((cmd, end) => end.Date >= cmd.BillingPeriodStart.Date).WithMessage("Billing period end date cannot be before start date.");
        RuleFor(x => x.TaxAmount).GreaterThanOrEqualTo(0).WithMessage("Tax amount cannot be negative.");
        RuleFor(x => x.Items).NotEmpty().WithMessage("Invoice must have at least one line item.");
        RuleForEach(x => x.Items).ChildRules(items =>
        {
            items.RuleFor(i => i.Description).NotEmpty().WithMessage("Description is required.")
                .MaximumLength(250).WithMessage("Description cannot exceed 250 characters.");
            items.RuleFor(i => i.Amount).GreaterThanOrEqualTo(0).WithMessage("Amount cannot be negative.");
            items.RuleFor(i => i.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than zero.");
            items.RuleFor(i => i.Type).IsInEnum().WithMessage("A valid line item type is required.");
        });
    }
}

public sealed class CreateManualInvoiceCommandHandler(
    IInvoiceRepository invoiceRepository,
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateManualInvoiceCommand, Result<InvoiceDto>>
{
    public async Task<Result<InvoiceDto>> Handle(CreateManualInvoiceCommand request, CancellationToken cancellationToken)
    {
        var resident = await residentRepository.GetByIdAsync(request.ResidentId, cancellationToken);
        if (resident == null)
        {
            var exists = await residentRepository.GetByIdIgnoreFiltersAsync(request.ResidentId, cancellationToken);
            if (exists != null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this resident is forbidden.");
            return Result<InvoiceDto>.Failure($"Resident with ID '{request.ResidentId}' was not found.");
        }

        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

        var invoice = Invoice.Create(
            tenantId: null,
            residentId: request.ResidentId,
            invoiceNumber: invoiceNumber,
            billingPeriodStart: request.BillingPeriodStart,
            billingPeriodEnd: request.BillingPeriodEnd,
            issueDate: request.IssueDate,
            dueDate: request.DueDate,
            taxAmount: request.TaxAmount
        );

        foreach (var item in request.Items)
        {
            invoice.AddLineItem(item.Description, item.Amount, item.Quantity, item.Type);
        }

        invoiceRepository.Add(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = MapToDto(invoice, resident.FullName);
        return Result<InvoiceDto>.Success(dto);
    }

    public static InvoiceDto MapToDto(Invoice invoice, string residentName)
    {
        var items = invoice.Items.Select(i => new InvoiceItemDto(
            i.Id,
            i.Description,
            i.Amount,
            i.Quantity,
            i.Type
        )).ToList();

        return new InvoiceDto(
            invoice.Id,
            invoice.ResidentId,
            residentName,
            invoice.InvoiceNumber,
            invoice.BillingPeriodStart,
            invoice.BillingPeriodEnd,
            invoice.IssueDate,
            invoice.DueDate,
            invoice.SubTotal,
            invoice.TaxAmount,
            invoice.TotalAmount,
            invoice.OutstandingAmount,
            invoice.Status,
            items,
            invoice.CreatedAt
        );
    }
}

public sealed record ApproveInvoiceCommand(Guid InvoiceId) : IRequest<Result<InvoiceDto>>;

public sealed class ApproveInvoiceCommandHandler(
    IInvoiceRepository invoiceRepository,
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ApproveInvoiceCommand, Result<InvoiceDto>>
{
    public async Task<Result<InvoiceDto>> Handle(ApproveInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await invoiceRepository.GetByIdAsync(request.InvoiceId, cancellationToken);
        if (invoice == null)
        {
            var exists = await invoiceRepository.GetByIdIgnoreFiltersAsync(request.InvoiceId, cancellationToken);
            if (exists != null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this invoice is forbidden.");
            return Result<InvoiceDto>.Failure($"Invoice with ID '{request.InvoiceId}' was not found.");
        }

        invoice.Approve();
        invoice.Issue(); // transition to Issued directly to allow payments immediately

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var resident = await residentRepository.GetByIdAsync(invoice.ResidentId, cancellationToken);
        var residentName = resident?.FullName ?? "Unknown";

        var dto = CreateManualInvoiceCommandHandler.MapToDto(invoice, residentName);
        return Result<InvoiceDto>.Success(dto);
    }
}

public sealed record CancelInvoiceCommand(Guid InvoiceId) : IRequest<Result<InvoiceDto>>;

public sealed class CancelInvoiceCommandHandler(
    IInvoiceRepository invoiceRepository,
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CancelInvoiceCommand, Result<InvoiceDto>>
{
    public async Task<Result<InvoiceDto>> Handle(CancelInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await invoiceRepository.GetByIdAsync(request.InvoiceId, cancellationToken);
        if (invoice == null)
        {
            var exists = await invoiceRepository.GetByIdIgnoreFiltersAsync(request.InvoiceId, cancellationToken);
            if (exists != null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this invoice is forbidden.");
            return Result<InvoiceDto>.Failure($"Invoice with ID '{request.InvoiceId}' was not found.");
        }

        invoice.Cancel();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var resident = await residentRepository.GetByIdAsync(invoice.ResidentId, cancellationToken);
        var residentName = resident?.FullName ?? "Unknown";

        var dto = CreateManualInvoiceCommandHandler.MapToDto(invoice, residentName);
        return Result<InvoiceDto>.Success(dto);
    }
}
