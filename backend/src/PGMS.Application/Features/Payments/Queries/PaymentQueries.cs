using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Billing.Dtos;
using PGMS.Application.Features.Payments.Commands;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Payments.Queries;

public sealed record GetPaymentsPagedQuery(
    int Page = 1,
    int PageSize = 25,
    Guid? ResidentId = null,
    string? Status = null
) : IRequest<Result<PagedPaymentsResult>>;

public sealed record PagedPaymentsResult(
    IReadOnlyList<PaymentDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

public sealed class GetPaymentsPagedQueryHandler(
    IPaymentRepository paymentRepository,
    IInvoiceRepository invoiceRepository,
    IResidentRepository residentRepository)
    : IRequestHandler<GetPaymentsPagedQuery, Result<PagedPaymentsResult>>
{
    public async Task<Result<PagedPaymentsResult>> Handle(GetPaymentsPagedQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await paymentRepository.GetPagedAsync(
            page,
            pageSize,
            request.ResidentId,
            request.Status,
            cancellationToken);

        var dtos = new List<PaymentDto>();

        foreach (var payment in items)
        {
            var resident = await residentRepository.GetByIdAsync(payment.ResidentId, cancellationToken);
            var residentName = resident?.FullName ?? "Unknown";

            // Resolve invoice numbers for the allocations
            var invoiceNumbers = new Dictionary<Guid, string>();
            foreach (var alloc in payment.Allocations)
            {
                if (!invoiceNumbers.ContainsKey(alloc.InvoiceId))
                {
                    var invoice = await invoiceRepository.GetByIdAsync(alloc.InvoiceId, cancellationToken);
                    invoiceNumbers[alloc.InvoiceId] = invoice?.InvoiceNumber ?? "Unknown";
                }
            }

            dtos.Add(RecordPaymentCommandHandler.MapToDto(payment, residentName, invoiceNumbers));
        }

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedPaymentsResult>.Success(
            new PagedPaymentsResult(dtos, totalCount, page, pageSize, totalPages));
    }
}

public sealed record GetPaymentByIdQuery(Guid Id) : IRequest<Result<PaymentDto>>;

public sealed class GetPaymentByIdQueryHandler(
    IPaymentRepository paymentRepository,
    IInvoiceRepository invoiceRepository,
    IResidentRepository residentRepository)
    : IRequestHandler<GetPaymentByIdQuery, Result<PaymentDto>>
{
    public async Task<Result<PaymentDto>> Handle(GetPaymentByIdQuery request, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(request.Id, cancellationToken);
        if (payment == null)
        {
            var exists = await paymentRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (exists != null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this payment is forbidden.");

            return Result<PaymentDto>.Failure($"Payment with ID '{request.Id}' was not found.");
        }

        var resident = await residentRepository.GetByIdAsync(payment.ResidentId, cancellationToken);
        var residentName = resident?.FullName ?? "Unknown";

        var invoiceNumbers = new Dictionary<Guid, string>();
        foreach (var alloc in payment.Allocations)
        {
            var invoice = await invoiceRepository.GetByIdAsync(alloc.InvoiceId, cancellationToken);
            invoiceNumbers[alloc.InvoiceId] = invoice?.InvoiceNumber ?? "Unknown";
        }

        var dto = RecordPaymentCommandHandler.MapToDto(payment, residentName, invoiceNumbers);
        return Result<PaymentDto>.Success(dto);
    }
}
