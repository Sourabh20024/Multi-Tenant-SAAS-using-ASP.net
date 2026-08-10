using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Complaint.Dtos;
using PGMS.Application.Features.Complaint.Commands;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;
using PGMS.Shared.Exceptions;

namespace PGMS.Application.Features.Complaint.Queries;

// ──────────────────────────────────────────────────────────────────────────────
// GET COMPLAINTS PAGED
// ──────────────────────────────────────────────────────────────────────────────
public sealed record GetComplaintsPagedQuery(
    int Page = 1,
    int PageSize = 25,
    Guid? PropertyId = null,
    Guid? ResidentId = null,
    ComplaintStatus? Status = null
) : IRequest<Result<PagedComplaintsResult>>;

public sealed record PagedComplaintsResult(
    IReadOnlyList<ComplaintDto> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages
);

public sealed class GetComplaintsPagedQueryHandler(
    IComplaintRepository complaintRepository,
    IResidentRepository residentRepository,
    IPropertyRepository propertyRepository,
    ICurrentUserService currentUserService,
    IIdentityService identityService)
    : IRequestHandler<GetComplaintsPagedQuery, Result<PagedComplaintsResult>>
{
    public async Task<Result<PagedComplaintsResult>> Handle(GetComplaintsPagedQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        Guid? resolvedResidentId = request.ResidentId;

        // Security check: Tenants can only see their own complaints
        if (currentUserService.IsInRole("Tenant"))
        {
            var userEmail = currentUserService.Email;
            if (string.IsNullOrEmpty(userEmail))
                return Result<PagedComplaintsResult>.Failure("User email context not found.");

            // Standard query filter handles tenant scope
            var residents = await residentRepository.GetPagedAsync(1, 100, searchTerm: userEmail, cancellationToken: cancellationToken);
            var resident = residents.Items.FirstOrDefault(r => r.Email != null && r.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (resident == null)
                return Result<PagedComplaintsResult>.Failure("Resident profile not found for the authenticated user.");

            resolvedResidentId = resident.Id;
        }

        var (items, totalCount) = await complaintRepository.GetPagedAsync(
            page,
            pageSize,
            request.PropertyId,
            resolvedResidentId,
            request.Status,
            cancellationToken);

        var dtos = new List<ComplaintDto>();
        foreach (var complaint in items)
        {
            var dto = await MapToDtoHelper.MapToDtoAsync(complaint, residentRepository, propertyRepository, identityService, cancellationToken);
            dtos.Add(dto);
        }

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedComplaintsResult>.Success(
            new PagedComplaintsResult(dtos, totalCount, page, pageSize, totalPages));
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// GET COMPLAINT BY ID
// ──────────────────────────────────────────────────────────────────────────────
public sealed record GetComplaintByIdQuery(Guid Id) : IRequest<Result<ComplaintDto>>;

public sealed class GetComplaintByIdQueryHandler(
    IComplaintRepository complaintRepository,
    IResidentRepository residentRepository,
    IPropertyRepository propertyRepository,
    ICurrentUserService currentUserService,
    IIdentityService identityService)
    : IRequestHandler<GetComplaintByIdQuery, Result<ComplaintDto>>
{
    public async Task<Result<ComplaintDto>> Handle(GetComplaintByIdQuery request, CancellationToken cancellationToken)
    {
        var complaint = await complaintRepository.GetByIdAsync(request.Id, cancellationToken);
        if (complaint == null)
        {
            var exists = await complaintRepository.GetByIdIgnoreFiltersAsync(request.Id, cancellationToken);
            if (exists != null)
                throw new ForbiddenException("Access to this complaint is forbidden.");

            return Result<ComplaintDto>.Failure($"Complaint with ID '{request.Id}' was not found.");
        }

        // Security check: Tenants can only see their own complaints
        if (currentUserService.IsInRole("Tenant"))
        {
            var userEmail = currentUserService.Email;
            if (string.IsNullOrEmpty(userEmail))
                return Result<ComplaintDto>.Failure("User email context not found.");

            var residents = await residentRepository.GetPagedAsync(1, 100, searchTerm: userEmail, cancellationToken: cancellationToken);
            var resident = residents.Items.FirstOrDefault(r => r.Email != null && r.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (resident == null || complaint.ResidentId != resident.Id)
                throw new ForbiddenException("Access to this complaint is forbidden.");
        }

        var dto = await MapToDtoHelper.MapToDtoAsync(complaint, residentRepository, propertyRepository, identityService, cancellationToken);
        return Result<ComplaintDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// GET COMPLAINT DASHBOARD STATS
// ──────────────────────────────────────────────────────────────────────────────
public sealed record GetComplaintDashboardQuery(Guid? PropertyId = null) : IRequest<Result<ComplaintStatsDto>>;

public sealed class GetComplaintDashboardQueryHandler(
    IComplaintRepository complaintRepository,
    IResidentRepository residentRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<GetComplaintDashboardQuery, Result<ComplaintStatsDto>>
{
    public async Task<Result<ComplaintStatsDto>> Handle(GetComplaintDashboardQuery request, CancellationToken cancellationToken)
    {
        Guid? resolvedResidentId = null;

        // Security check: Tenants can only see stats for their own complaints
        if (currentUserService.IsInRole("Tenant"))
        {
            var userEmail = currentUserService.Email;
            if (string.IsNullOrEmpty(userEmail))
                return Result<ComplaintStatsDto>.Failure("User email context not found.");

            var residents = await residentRepository.GetPagedAsync(1, 100, searchTerm: userEmail, cancellationToken: cancellationToken);
            var resident = residents.Items.FirstOrDefault(r => r.Email != null && r.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (resident == null)
                return Result<ComplaintStatsDto>.Failure("Resident profile not found for the authenticated user.");

            resolvedResidentId = resident.Id;
        }

        var stats = await complaintRepository.GetStatsAsync(request.PropertyId, resolvedResidentId, cancellationToken);
        return Result<ComplaintStatsDto>.Success(stats);
    }
}
