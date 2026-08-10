using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Billing.Dtos;

public sealed record InvoiceDto(
    Guid Id,
    Guid ResidentId,
    string ResidentName,
    string InvoiceNumber,
    DateTime BillingPeriodStart,
    DateTime BillingPeriodEnd,
    DateTime IssueDate,
    DateTime DueDate,
    decimal SubTotal,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal OutstandingAmount,
    InvoiceStatus Status,
    List<InvoiceItemDto> Items,
    DateTimeOffset CreatedAt
);

public sealed record InvoiceItemDto(
    Guid Id,
    string Description,
    decimal Amount,
    int Quantity,
    InvoiceItemType Type
);

public sealed record PaymentDto(
    Guid Id,
    Guid ResidentId,
    string ResidentName,
    decimal Amount,
    PaymentMethod PaymentMethod,
    string? TransactionReference,
    PaymentStatus Status,
    DateTime Date,
    List<PaymentAllocationDto> Allocations,
    DateTimeOffset CreatedAt
);

public sealed record PaymentAllocationDto(
    Guid Id,
    Guid InvoiceId,
    string InvoiceNumber,
    decimal Amount
);
