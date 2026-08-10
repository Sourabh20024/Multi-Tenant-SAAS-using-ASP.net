using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Common.Security;
using PGMS.Shared.Responses;

namespace PGMS.Api.Controllers;

/// <summary>
/// Platform administration endpoints. SuperAdmin only.
/// </summary>
[ApiController]
[Route("api/v1/admin")]
[Produces("application/json")]
[Authorize(Policy = Policies.RequireSuperAdmin)]
public sealed class AdminController(IIdentityService identityService) : ControllerBase
{
    /// <summary>
    /// List all PG Owners pending registration approval.
    /// </summary>
    [HttpGet("pending-owners")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> GetPendingOwners(CancellationToken ct)
    {
        var result = await identityService.GetPendingOwnersAsync(ct);
        return result.IsSuccess 
            ? Ok(ApiResponse<object>.Ok(result.Value!, "Pending PG Owners retrieved."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }

    /// <summary>
    /// Approve a pending PG Owner's registration.
    /// </summary>
    [HttpPost("approve-owner/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), 200)]
    [ProducesResponseType(typeof(ApiResponse<object>), 400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    public async Task<IActionResult> ApproveOwner(Guid id, CancellationToken ct)
    {
        var result = await identityService.ApprovePgOwnerAsync(id, ct);
        return result.IsSuccess 
            ? Ok(ApiResponse<object>.Ok(new { }, "PG Owner registration approved successfully."))
            : BadRequest(ApiResponse<object>.Fail(result.Error!));
    }
}
