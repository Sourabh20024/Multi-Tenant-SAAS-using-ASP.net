using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Billing.Commands;
using PGMS.Application.Features.Billing.Dtos;
using PGMS.Application.Features.Billing.Queries;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

[ApiController]
[Route("api/v1/billing")]
[Produces("application/json")]
[Authorize]
public sealed class BillingController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<PagedInvoicesResult>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetInvoices(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] Guid? residentId = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetInvoicesPagedQuery(page, pageSize, residentId, status), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<PagedInvoicesResult>.Ok(result.Value!, "Invoices retrieved successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetInvoiceById(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetInvoiceByIdQuery(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<InvoiceDto>.Ok(result.Value!, "Invoice retrieved successfully."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateManualInvoiceRequest request, CancellationToken ct)
    {
        var command = new CreateManualInvoiceCommand(
            request.ResidentId,
            request.BillingPeriodStart,
            request.BillingPeriodEnd,
            request.IssueDate,
            request.DueDate,
            request.TaxAmount,
            request.Items.Select(i => new CreateInvoiceItemCommand(i.Description, i.Amount, i.Quantity, i.Type)).ToList()
        );

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetInvoiceById), new { id = result.Value!.Id }, ApiResponse<InvoiceDto>.Ok(result.Value!, "Invoice created successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> ApproveInvoice(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new ApproveInvoiceCommand(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<InvoiceDto>.Ok(result.Value!, "Invoice approved successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> CancelInvoice(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new CancelInvoiceCommand(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<InvoiceDto>.Ok(result.Value!, "Invoice cancelled successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

public sealed record CreateManualInvoiceRequest(
    Guid ResidentId,
    DateTime BillingPeriodStart,
    DateTime BillingPeriodEnd,
    DateTime IssueDate,
    DateTime DueDate,
    decimal TaxAmount,
    List<CreateInvoiceItemRequest> Items
);

public sealed record CreateInvoiceItemRequest(
    string Description,
    decimal Amount,
    int Quantity,
    Domain.Enums.InvoiceItemType Type
);
