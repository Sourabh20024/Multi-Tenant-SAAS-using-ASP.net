using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Security;
using PGMS.Application.Features.Billing.Dtos;
using PGMS.Application.Features.Payments.Commands;
using PGMS.Application.Features.Payments.Queries;
using PGMS.Domain.Enums;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

[ApiController]
[Route("api/v1/payments")]
[Produces("application/json")]
[Authorize]
public sealed class PaymentsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<PagedPaymentsResult>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetPayments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] Guid? residentId = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        var result = await mediator.Send(new GetPaymentsPagedQuery(page, pageSize, residentId, status), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<PagedPaymentsResult>.Ok(result.Value!, "Payments retrieved successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Policies.RequireManagement)]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 404)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetPaymentById(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetPaymentByIdQuery(id), ct);

        return result.IsSuccess
            ? Ok(ApiResponse<PaymentDto>.Ok(result.Value!, "Payment retrieved successfully."))
            : NotFound(ApiResponse<object>.Fail(result.Error!));
    }

    [HttpPost]
    [Authorize(Policy = Policies.RequireStaffOrAbove)]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> RecordPayment([FromBody] RecordPaymentRequest request, CancellationToken ct)
    {
        var command = new RecordPaymentCommand(
            request.ResidentId,
            request.Amount,
            request.PaymentMethod,
            request.TransactionReference,
            request.Date,
            request.Allocations.Select(a => new RecordPaymentAllocationCommand(a.InvoiceId, a.Amount)).ToList()
        );

        var result = await mediator.Send(command, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetPaymentById), new { id = result.Value!.Id }, ApiResponse<PaymentDto>.Ok(result.Value!, "Payment recorded successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}

public sealed record RecordPaymentRequest(
    Guid ResidentId,
    decimal Amount,
    PaymentMethod PaymentMethod,
    string? TransactionReference,
    DateTime Date,
    List<RecordPaymentAllocationRequest> Allocations
);

public sealed record RecordPaymentAllocationRequest(
    Guid InvoiceId,
    decimal Amount
);
