using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Billing.Commands;
using PGMS.Application.Features.Billing.Dtos;
using PGMS.Domain.Entities.Billing;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Billing.Queries;

public sealed record GetInvoicesPagedQuery(
    int Page = 1,
    int PageSize = 25,
    Guid? ResidentId = null,
    string? Status = null
) : IRequest<Result<PagedInvoicesResult>>;

public sealed record PagedInvoicesResult(
    IReadOnlyList<InvoiceDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

public sealed class GetInvoicesPagedQueryHandler(
    IInvoiceRepository invoiceRepository,
    IResidentRepository residentRepository)
    : IRequestHandler<GetInvoicesPagedQuery, Result<PagedInvoicesResult>>
{
    public async Task<Result<PagedInvoicesResult>> Handle(GetInvoicesPagedQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, totalCount) = await invoiceRepository.GetPagedAsync(
            page,
            pageSize,
            request.ResidentId,
            request.Status,
            cancellationToken);

        var dtos = new List<InvoiceDto>();

        foreach (var invoice in items)
        {
            var resident = await residentRepository.GetByIdAsync(invoice.ResidentId, cancellationToken);
            var residentName = resident?.FullName ?? "Unknown";

            dtos.Add(CreateManualInvoiceCommandHandler.MapToDto(invoice, residentName));
        }

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedInvoicesResult>.Success(
            new PagedInvoicesResult(dtos, totalCount, page, pageSize, totalPages));
    }
}

public sealed record GetInvoiceByIdQuery(Guid Id) : IRequest<Result<InvoiceDto>>;

public sealed class GetInvoiceByIdQueryHandler(
    IInvoiceRepository invoiceRepository,
    IResidentRepository residentRepository)
    : IRequestHandler<GetInvoiceByIdQuery, Result<InvoiceDto>>
{
    public async Task<Result<InvoiceDto>> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        var invoice = await invoiceRepository.GetByIdAsync(request.Id, cancellationToken);
        if (invoice == null)
        {
            var exists = await invoiceRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (exists != null)
                throw new PGMS.Shared.Exceptions.ForbiddenException("Access to this invoice is forbidden.");

            return Result<InvoiceDto>.Failure($"Invoice with ID '{request.Id}' was not found.");
        }

        var resident = await residentRepository.GetByIdAsync(invoice.ResidentId, cancellationToken);
        var residentName = resident?.FullName ?? "Unknown";

        var dto = CreateManualInvoiceCommandHandler.MapToDto(invoice, residentName);
        return Result<InvoiceDto>.Success(dto);
    }
}
