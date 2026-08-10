using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Staff.Dtos;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Staff.Queries;

// ──────────────────────────────────────────────────────────────────────────
// GET STAFF PROFILES
// ──────────────────────────────────────────────────────────────────────────

public sealed record GetStaffProfilesQuery(
    int Page = 1,
    int PageSize = 10,
    bool? IsActive = null
) : IRequest<Result<PagedStaffProfilesDto>>;

public sealed class GetStaffProfilesQueryValidator : AbstractValidator<GetStaffProfilesQuery>
{
    public GetStaffProfilesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("Page must be greater than 0.");
        RuleFor(x => x.PageSize).GreaterThan(0).WithMessage("PageSize must be greater than 0.");
    }
}

public sealed class GetStaffProfilesQueryHandler(
    IStaffRepository staffRepository,
    IIdentityService identityService)
    : IRequestHandler<GetStaffProfilesQuery, Result<PagedStaffProfilesDto>>
{
    public async Task<Result<PagedStaffProfilesDto>> Handle(GetStaffProfilesQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await staffRepository.GetPagedProfilesAsync(request.Page, request.PageSize, cancellationToken);

        // Map to DTOs. Since the profile contains UserId, we resolve user details.
        // We can do this via identityService lookup.
        var dtos = new List<StaffProfileDto>();
        foreach (var p in items)
        {
            var userResult = await identityService.GetProfileAsync(p.UserId, cancellationToken);
            var fullName = "Unknown User";
            var email = "unknown@domain.com";
            var phone = "";
            if (userResult.IsSuccess)
            {
                fullName = userResult.Value!.FullName;
                email = userResult.Value!.Email;
                phone = userResult.Value!.PhoneNumber;
            }

            // Optional status filter
            if (request.IsActive.HasValue && p.IsActive != request.IsActive.Value)
                continue;

            dtos.Add(new StaffProfileDto(
                Id: p.Id,
                UserId: p.UserId,
                FullName: fullName,
                Email: email,
                PhoneNumber: phone,
                Role: p.Role.ToString(),
                Specialization: p.Specialization,
                IsActive: p.IsActive,
                CreatedAt: p.CreatedAt));
        }

        return Result<PagedStaffProfilesDto>.Success(new PagedStaffProfilesDto(dtos, totalCount));
    }
}

// ──────────────────────────────────────────────────────────────────────────
// GET STAFF SHIFTS
// ──────────────────────────────────────────────────────────────────────────

public sealed record GetStaffShiftsQuery(
    int Page = 1,
    int PageSize = 10,
    Guid? PropertyId = null,
    Guid? StaffId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null
) : IRequest<Result<PagedStaffShiftsDto>>;

public sealed class GetStaffShiftsQueryValidator : AbstractValidator<GetStaffShiftsQuery>
{
    public GetStaffShiftsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("Page must be greater than 0.");
        RuleFor(x => x.PageSize).GreaterThan(0).WithMessage("PageSize must be greater than 0.");
    }
}

public sealed class GetStaffShiftsQueryHandler(
    IStaffRepository staffRepository,
    IPropertyRepository propertyRepository,
    IIdentityService identityService)
    : IRequestHandler<GetStaffShiftsQuery, Result<PagedStaffShiftsDto>>
{
    public async Task<Result<PagedStaffShiftsDto>> Handle(GetStaffShiftsQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await staffRepository.GetPagedShiftsAsync(
            request.Page,
            request.PageSize,
            request.PropertyId,
            request.StaffId,
            request.FromDate,
            request.ToDate,
            cancellationToken);

        var dtos = new List<StaffShiftDto>();
        foreach (var s in items)
        {
            var propertyName = "Unknown Property";
            var property = await propertyRepository.GetByIdAsync(s.PropertyId, cancellationToken);
            if (property != null)
            {
                propertyName = property.Name;
            }

            var staffName = "Unknown Staff";
            var staffRole = "Staff";
            var staff = await staffRepository.GetProfileByIdAsync(s.StaffId, cancellationToken);
            if (staff != null)
            {
                var userResult = await identityService.GetProfileAsync(staff.UserId, cancellationToken);
                if (userResult.IsSuccess)
                {
                    staffName = userResult.Value!.FullName;
                }
                staffRole = staff.Role.ToString();
            }

            dtos.Add(new StaffShiftDto(
                Id: s.Id,
                PropertyId: s.PropertyId,
                PropertyName: propertyName,
                StaffId: s.StaffId,
                StaffName: staffName,
                StaffRole: staffRole,
                StartTime: s.StartTime,
                EndTime: s.EndTime,
                Status: s.Status.ToString(),
                Notes: s.Notes));
        }

        return Result<PagedStaffShiftsDto>.Success(new PagedStaffShiftsDto(dtos, totalCount));
    }
}

// ──────────────────────────────────────────────────────────────────────────
// GET STAFF LEAVES
// ──────────────────────────────────────────────────────────────────────────

public sealed record GetStaffLeavesQuery(
    int Page = 1,
    int PageSize = 10,
    Guid? StaffId = null,
    LeaveApprovalStatus? Status = null
) : IRequest<Result<PagedStaffLeavesDto>>;

public sealed class GetStaffLeavesQueryValidator : AbstractValidator<GetStaffLeavesQuery>
{
    public GetStaffLeavesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0).WithMessage("Page must be greater than 0.");
        RuleFor(x => x.PageSize).GreaterThan(0).WithMessage("PageSize must be greater than 0.");
    }
}

public sealed class GetStaffLeavesQueryHandler(
    IStaffRepository staffRepository,
    IIdentityService identityService)
    : IRequestHandler<GetStaffLeavesQuery, Result<PagedStaffLeavesDto>>
{
    public async Task<Result<PagedStaffLeavesDto>> Handle(GetStaffLeavesQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await staffRepository.GetPagedLeavesAsync(
            request.Page,
            request.PageSize,
            request.StaffId,
            request.Status,
            cancellationToken);

        var dtos = new List<StaffLeaveDto>();
        foreach (var l in items)
        {
            var staffName = "Unknown Staff";
            var staff = await staffRepository.GetProfileByIdAsync(l.StaffId, cancellationToken);
            if (staff != null)
            {
                var userResult = await identityService.GetProfileAsync(staff.UserId, cancellationToken);
                if (userResult.IsSuccess)
                {
                    staffName = userResult.Value!.FullName;
                }
            }

            dtos.Add(new StaffLeaveDto(
                Id: l.Id,
                StaffId: l.StaffId,
                StaffName: staffName,
                StartDate: l.StartDate,
                EndDate: l.EndDate,
                Reason: l.Reason,
                Status: l.Status.ToString(),
                RejectionReason: l.RejectionReason));
        }

        return Result<PagedStaffLeavesDto>.Success(new PagedStaffLeavesDto(dtos, totalCount));
    }
}
