using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Visitors.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Visitors.Queries;

// ──────────────────────────────────────────────────────────────────────────────
// GET VISITS (PAGED)
// ──────────────────────────────────────────────────────────────────────────────
public sealed record GetVisitorVisitsQuery(
    int Page = 1,
    int PageSize = 20,
    Guid? ResidentId = null,
    Guid? PropertyId = null,
    VisitStatus? Status = null
) : IRequest<Result<PagedVisitorVisitsDto>>;

public sealed class GetVisitorVisitsQueryHandler(
    IVisitorRepository visitorRepository,
    IResidentRepository residentRepository,
    IPropertyRepository propertyRepository)
    : IRequestHandler<GetVisitorVisitsQuery, Result<PagedVisitorVisitsDto>>
{
    public async Task<Result<PagedVisitorVisitsDto>> Handle(GetVisitorVisitsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (visits, totalCount) = await visitorRepository.GetPagedVisitsAsync(
            page, pageSize, request.ResidentId, request.PropertyId, request.Status, cancellationToken);

        var items = new List<VisitorVisitDto>();
        foreach (var visit in visits)
        {
            var visitor = await visitorRepository.GetByIdAsync(visit.VisitorId, cancellationToken);
            var resident = await residentRepository.GetByIdAsync(visit.ResidentId, cancellationToken);
            var property = await propertyRepository.GetByIdAsync(visit.PropertyId, cancellationToken);
            var pass = await visitorRepository.GetPassByVisitIdAsync(visit.Id, cancellationToken);

            VisitorPassDto? passDto = null;
            if (pass != null)
                passDto = new VisitorPassDto(pass.Id, pass.VisitorVisitId, pass.PassCode, pass.QRCodeUrl, pass.ExpireAt, pass.IsUsed);

            items.Add(new VisitorVisitDto(
                visit.Id,
                visitor?.Id ?? visit.VisitorId,
                visitor?.FullName ?? "Unknown",
                visitor?.MobileNumber ?? "Unknown",
                visit.ResidentId,
                resident?.FullName ?? "Unknown",
                visit.PropertyId,
                property?.Name ?? "Unknown",
                visit.VisitDate,
                visit.Purpose,
                visit.CheckInTime,
                visit.CheckOutTime,
                visit.Status,
                visit.RejectionReason,
                passDto,
                visit.CreatedAt));
        }

        return Result<PagedVisitorVisitsDto>.Success(new PagedVisitorVisitsDto(items, totalCount, page, pageSize));
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// GET VISIT BY ID
// ──────────────────────────────────────────────────────────────────────────────
public sealed record GetVisitorVisitByIdQuery(Guid VisitId) : IRequest<Result<VisitorVisitDto>>;

public sealed class GetVisitorVisitByIdQueryHandler(
    IVisitorRepository visitorRepository,
    IResidentRepository residentRepository,
    IPropertyRepository propertyRepository)
    : IRequestHandler<GetVisitorVisitByIdQuery, Result<VisitorVisitDto>>
{
    public async Task<Result<VisitorVisitDto>> Handle(GetVisitorVisitByIdQuery request, CancellationToken cancellationToken)
    {
        var visit = await visitorRepository.GetVisitByIdAsync(request.VisitId, cancellationToken);
        if (visit == null)
            return Result<VisitorVisitDto>.Failure($"Visit with ID '{request.VisitId}' was not found.");

        var visitor = await visitorRepository.GetByIdAsync(visit.VisitorId, cancellationToken);
        var resident = await residentRepository.GetByIdAsync(visit.ResidentId, cancellationToken);
        var property = await propertyRepository.GetByIdAsync(visit.PropertyId, cancellationToken);
        var pass = await visitorRepository.GetPassByVisitIdAsync(visit.Id, cancellationToken);

        VisitorPassDto? passDto = null;
        if (pass != null)
            passDto = new VisitorPassDto(pass.Id, pass.VisitorVisitId, pass.PassCode, pass.QRCodeUrl, pass.ExpireAt, pass.IsUsed);

        var dto = new VisitorVisitDto(
            visit.Id,
            visitor?.Id ?? visit.VisitorId,
            visitor?.FullName ?? "Unknown",
            visitor?.MobileNumber ?? "Unknown",
            visit.ResidentId,
            resident?.FullName ?? "Unknown",
            visit.PropertyId,
            property?.Name ?? "Unknown",
            visit.VisitDate,
            visit.Purpose,
            visit.CheckInTime,
            visit.CheckOutTime,
            visit.Status,
            visit.RejectionReason,
            passDto,
            visit.CreatedAt);

        return Result<VisitorVisitDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// GET PASS BY CODE (security desk lookup)
// ──────────────────────────────────────────────────────────────────────────────
public sealed record GetPassByCodeQuery(string PassCode) : IRequest<Result<VisitorPassDto>>;

public sealed class GetPassByCodeQueryHandler(IVisitorRepository visitorRepository, IDateTimeProvider dateTimeProvider)
    : IRequestHandler<GetPassByCodeQuery, Result<VisitorPassDto>>
{
    public async Task<Result<VisitorPassDto>> Handle(GetPassByCodeQuery request, CancellationToken cancellationToken)
    {
        var pass = await visitorRepository.GetPassByCodeAsync(request.PassCode, cancellationToken);
        if (pass == null)
            return Result<VisitorPassDto>.Failure("No visitor pass found with the provided code.");

        var dto = new VisitorPassDto(pass.Id, pass.VisitorVisitId, pass.PassCode, pass.QRCodeUrl, pass.ExpireAt, pass.IsUsed);
        return Result<VisitorPassDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// GET BLACKLIST (PAGED)
// ──────────────────────────────────────────────────────────────────────────────
public sealed record GetBlacklistQuery(int Page = 1, int PageSize = 20) : IRequest<Result<IReadOnlyList<VisitorBlacklistDto>>>;

public sealed class GetBlacklistQueryHandler(IVisitorRepository visitorRepository)
    : IRequestHandler<GetBlacklistQuery, Result<IReadOnlyList<VisitorBlacklistDto>>>
{
    public async Task<Result<IReadOnlyList<VisitorBlacklistDto>>> Handle(GetBlacklistQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var (items, _) = await visitorRepository.GetPagedBlacklistAsync(page, pageSize, cancellationToken);
        var dtos = items.Select(b => new VisitorBlacklistDto(b.Id, b.MobileNumber, b.Reason, b.IsActive, b.CreatedAt)).ToList();
        return Result<IReadOnlyList<VisitorBlacklistDto>>.Success(dtos);
    }
}
