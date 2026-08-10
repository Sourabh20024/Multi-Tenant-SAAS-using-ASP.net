using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Staff.Dtos;
using PGMS.Domain.Entities.Staff;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Staff.Commands;

// ──────────────────────────────────────────────────────────────────────────
// CREATE STAFF PROFILE
// ──────────────────────────────────────────────────────────────────────────

public sealed record CreateStaffProfileCommand(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    StaffRole Role,
    string? Specialization
) : IRequest<Result<StaffProfileDto>>;

public sealed class CreateStaffProfileCommandValidator : AbstractValidator<CreateStaffProfileCommand>
{
    public CreateStaffProfileCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MaximumLength(50).WithMessage("First name cannot exceed 50 characters.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MaximumLength(50).WithMessage("Last name cannot exceed 50 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(20).WithMessage("Phone number cannot exceed 20 characters.");

        RuleFor(x => x.Role)
            .IsInEnum().WithMessage("Invalid staff role.");

        RuleFor(x => x.Specialization)
            .MaximumLength(100).WithMessage("Specialization cannot exceed 100 characters.");
    }
}

public sealed class CreateStaffProfileCommandHandler(
    IStaffRepository staffRepository,
    IUnitOfWork unitOfWork,
    IIdentityService identityService,
    ICurrentTenantService currentTenantService,
    IDateTimeProvider dateTimeProvider)
    : IRequestHandler<CreateStaffProfileCommand, Result<StaffProfileDto>>
{
    public async Task<Result<StaffProfileDto>> Handle(CreateStaffProfileCommand request, CancellationToken cancellationToken)
    {
        // 1. Check if profile already exists in this tenant (we can also check if identity registration succeeds)
        var tenantId = currentTenantService.TenantId;

        // Generate default password for testing purposes
        var tempPassword = "Staff@12345";

        // 2. Register user through IdentityService mapping
        var result = await identityService.RegisterAsync(
            email: request.Email,
            password: tempPassword,
            firstName: request.FirstName,
            lastName: request.LastName,
            phone: request.PhoneNumber,
            role: "Staff", // User role in application
            tenantId: tenantId,
            ct: cancellationToken);

        if (!result.IsSuccess)
            return Result<StaffProfileDto>.Failure(result.Error ?? "Error registering staff user account.");

        var authResponse = result.Value!;

        // 3. Create the StaffProfile entity linked to the registered user
        var profile = StaffProfile.Create(
            userId: authResponse.User.Id,
            role: request.Role,
            specialization: request.Specialization,
            tenantId: tenantId);

        staffRepository.AddProfile(profile);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new StaffProfileDto(
            Id: profile.Id,
            UserId: profile.UserId,
            FullName: authResponse.User.FullName,
            Email: authResponse.User.Email,
            PhoneNumber: authResponse.User.PhoneNumber,
            Role: profile.Role.ToString(),
            Specialization: profile.Specialization,
            IsActive: profile.IsActive,
            CreatedAt: profile.CreatedAt);

        return Result<StaffProfileDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────
// UPDATE STAFF PROFILE
// ──────────────────────────────────────────────────────────────────────────

public sealed record UpdateStaffProfileCommand(
    Guid Id,
    StaffRole Role,
    string? Specialization,
    bool IsActive
) : IRequest<Result<StaffProfileDto>>;

public sealed class UpdateStaffProfileCommandValidator : AbstractValidator<UpdateStaffProfileCommand>
{
    public UpdateStaffProfileCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Staff profile ID is required.");
        RuleFor(x => x.Role).IsInEnum().WithMessage("Invalid staff role.");
        RuleFor(x => x.Specialization).MaximumLength(100).WithMessage("Specialization cannot exceed 100 characters.");
    }
}

public sealed class UpdateStaffProfileCommandHandler(
    IStaffRepository staffRepository,
    IIdentityService identityService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateStaffProfileCommand, Result<StaffProfileDto>>
{
    public async Task<Result<StaffProfileDto>> Handle(UpdateStaffProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await staffRepository.GetProfileByIdAsync(request.Id, cancellationToken);
        if (profile == null)
            return Result<StaffProfileDto>.Failure($"Staff profile with ID '{request.Id}' was not found.");

        profile.Update(request.Role, request.Specialization, request.IsActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Fetch User Info to build DTO
        var userResult = await identityService.GetProfileAsync(profile.UserId, cancellationToken);
        var fullName = "";
        var email = "";
        var phone = "";
        if (userResult.IsSuccess)
        {
            fullName = userResult.Value!.FullName;
            email = userResult.Value!.Email;
            phone = userResult.Value!.PhoneNumber;
        }

        var dto = new StaffProfileDto(
            Id: profile.Id,
            UserId: profile.UserId,
            FullName: fullName,
            Email: email,
            PhoneNumber: phone,
            Role: profile.Role.ToString(),
            Specialization: profile.Specialization,
            IsActive: profile.IsActive,
            CreatedAt: profile.CreatedAt);

        return Result<StaffProfileDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────
// SCHEDULE SHIFT
// ──────────────────────────────────────────────────────────────────────────

public sealed record ScheduleShiftCommand(
    Guid PropertyId,
    Guid StaffId,
    DateTime StartTime,
    DateTime EndTime,
    string? Notes
) : IRequest<Result<StaffShiftDto>>;

public sealed class ScheduleShiftCommandValidator : AbstractValidator<ScheduleShiftCommand>
{
    public ScheduleShiftCommandValidator()
    {
        RuleFor(x => x.PropertyId).NotEmpty().WithMessage("Property ID is required.");
        RuleFor(x => x.StaffId).NotEmpty().WithMessage("Staff Profile ID is required.");
        RuleFor(x => x.StartTime).NotEmpty().WithMessage("Start time is required.");
        RuleFor(x => x.EndTime).NotEmpty().WithMessage("End time is required.")
            .GreaterThan(x => x.StartTime).WithMessage("End time must be after start time.");
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Notes cannot exceed 500 characters.");
    }
}

public sealed class ScheduleShiftCommandHandler(
    IStaffRepository staffRepository,
    IPropertyRepository propertyRepository,
    IIdentityService identityService,
    IUnitOfWork unitOfWork,
    ICurrentTenantService currentTenantService)
    : IRequestHandler<ScheduleShiftCommand, Result<StaffShiftDto>>
{
    public async Task<Result<StaffShiftDto>> Handle(ScheduleShiftCommand request, CancellationToken cancellationToken)
    {
        // 1. Verify staff profile exists and is active
        var staff = await staffRepository.GetProfileByIdAsync(request.StaffId, cancellationToken);
        if (staff == null)
            return Result<StaffShiftDto>.Failure($"Staff profile with ID '{request.StaffId}' was not found.");

        if (!staff.IsActive)
            return Result<StaffShiftDto>.Failure("Cannot schedule shift for inactive staff.");

        // 2. Verify property exists in tenant
        var property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);
        if (property == null)
            return Result<StaffShiftDto>.Failure($"Property with ID '{request.PropertyId}' was not found.");

        // 3. Prevent overlapping shifts for the same staff member
        var hasOverlap = await staffRepository.HasOverlapAsync(
            request.StaffId, request.StartTime, request.EndTime, null, cancellationToken);

        if (hasOverlap)
            return Result<StaffShiftDto>.Failure("Staff member has another overlapping shift scheduled during this timeline.");

        // 4. Create and save shift
        var tenantId = currentTenantService.TenantId;
        var shift = StaffShift.Create(
            propertyId: request.PropertyId,
            staffId: request.StaffId,
            startTime: request.StartTime,
            endTime: request.EndTime,
            notes: request.Notes,
            tenantId: tenantId);

        staffRepository.AddShift(shift);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Fetch user data for DTO Name mapping
        var userResult = await identityService.GetProfileAsync(staff.UserId, cancellationToken);
        var staffName = userResult.IsSuccess ? userResult.Value!.FullName : "Unknown Staff";

        var dto = new StaffShiftDto(
            Id: shift.Id,
            PropertyId: shift.PropertyId,
            PropertyName: property.Name,
            StaffId: shift.StaffId,
            StaffName: staffName,
            StaffRole: staff.Role.ToString(),
            StartTime: shift.StartTime,
            EndTime: shift.EndTime,
            Status: shift.Status.ToString(),
            Notes: shift.Notes);

        return Result<StaffShiftDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────
// UPDATE SHIFT STATUS
// ──────────────────────────────────────────────────────────────────────────

public sealed record UpdateShiftStatusCommand(
    Guid Id,
    ShiftStatus Status,
    string? Notes
) : IRequest<Result<StaffShiftDto>>;

public sealed class UpdateShiftStatusCommandValidator : AbstractValidator<UpdateShiftStatusCommand>
{
    public UpdateShiftStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Shift ID is required.");
        RuleFor(x => x.Status).IsInEnum().WithMessage("Invalid shift status.");
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Notes cannot exceed 500 characters.");
    }
}

public sealed class UpdateShiftStatusCommandHandler(
    IStaffRepository staffRepository,
    IPropertyRepository propertyRepository,
    IIdentityService identityService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateShiftStatusCommand, Result<StaffShiftDto>>
{
    public async Task<Result<StaffShiftDto>> Handle(UpdateShiftStatusCommand request, CancellationToken cancellationToken)
    {
        var shift = await staffRepository.GetShiftByIdAsync(request.Id, cancellationToken);
        if (shift == null)
            return Result<StaffShiftDto>.Failure($"Shift with ID '{request.Id}' was not found.");

        shift.UpdateStatus(request.Status);
        if (request.Notes != null)
        {
            shift.UpdateNotes(request.Notes);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Fetch property
        var property = await propertyRepository.GetByIdAsync(shift.PropertyId, cancellationToken);
        var propertyName = property?.Name ?? "Unknown Property";

        // Fetch staff
        var staff = await staffRepository.GetProfileByIdAsync(shift.StaffId, cancellationToken);
        var staffName = "Unknown Staff";
        var staffRole = "Staff";
        if (staff != null)
        {
            var userResult = await identityService.GetProfileAsync(staff.UserId, cancellationToken);
            if (userResult.IsSuccess)
            {
                staffName = userResult.Value!.FullName;
            }
            staffRole = staff.Role.ToString();
        }

        var dto = new StaffShiftDto(
            Id: shift.Id,
            PropertyId: shift.PropertyId,
            PropertyName: propertyName,
            StaffId: shift.StaffId,
            StaffName: staffName,
            StaffRole: staffRole,
            StartTime: shift.StartTime,
            EndTime: shift.EndTime,
            Status: shift.Status.ToString(),
            Notes: shift.Notes);

        return Result<StaffShiftDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────
// REQUEST LEAVE
// ──────────────────────────────────────────────────────────────────────────

public sealed record RequestStaffLeaveCommand(
    Guid StaffId,
    DateTime StartDate,
    DateTime EndDate,
    string Reason
) : IRequest<Result<StaffLeaveDto>>;

public sealed class RequestStaffLeaveCommandValidator : AbstractValidator<RequestStaffLeaveCommand>
{
    public RequestStaffLeaveCommandValidator()
    {
        RuleFor(x => x.StaffId).NotEmpty().WithMessage("Staff profile ID is required.");
        RuleFor(x => x.StartDate).NotEmpty().WithMessage("Start date is required.");
        RuleFor(x => x.EndDate).NotEmpty().WithMessage("End date is required.")
            .GreaterThanOrEqualTo(x => x.StartDate).WithMessage("End date cannot be before start date.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Reason is required.")
            .MaximumLength(500).WithMessage("Reason cannot exceed 500 characters.");
    }
}

public sealed class RequestStaffLeaveCommandHandler(
    IStaffRepository staffRepository,
    IIdentityService identityService,
    IUnitOfWork unitOfWork,
    ICurrentTenantService currentTenantService)
    : IRequestHandler<RequestStaffLeaveCommand, Result<StaffLeaveDto>>
{
    public async Task<Result<StaffLeaveDto>> Handle(RequestStaffLeaveCommand request, CancellationToken cancellationToken)
    {
        var staff = await staffRepository.GetProfileByIdAsync(request.StaffId, cancellationToken);
        if (staff == null)
            return Result<StaffLeaveDto>.Failure($"Staff profile with ID '{request.StaffId}' was not found.");

        if (!staff.IsActive)
            return Result<StaffLeaveDto>.Failure("Cannot request leave for inactive staff.");

        var tenantId = currentTenantService.TenantId;
        var leave = StaffLeave.Create(
            staffId: request.StaffId,
            startDate: request.StartDate,
            endDate: request.EndDate,
            reason: request.Reason,
            tenantId: tenantId);

        staffRepository.AddLeave(leave);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var userResult = await identityService.GetProfileAsync(staff.UserId, cancellationToken);
        var staffName = userResult.IsSuccess ? userResult.Value!.FullName : "Unknown Staff";

        var dto = new StaffLeaveDto(
            Id: leave.Id,
            StaffId: leave.StaffId,
            StaffName: staffName,
            StartDate: leave.StartDate,
            EndDate: leave.EndDate,
            Reason: leave.Reason,
            Status: leave.Status.ToString(),
            RejectionReason: leave.RejectionReason);

        return Result<StaffLeaveDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────
// APPROVE / LEAVE STATUS ACTIONS
// ──────────────────────────────────────────────────────────────────────────

public sealed record ApproveStaffLeaveCommand(
    Guid Id,
    bool Approved,
    string? RejectionReason
) : IRequest<Result<StaffLeaveDto>>;

public sealed class ApproveStaffLeaveCommandValidator : AbstractValidator<ApproveStaffLeaveCommand>
{
    public ApproveStaffLeaveCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Leave ID is required.");
        RuleFor(x => x.RejectionReason)
            .MaximumLength(500).WithMessage("Rejection reason cannot exceed 500 characters.");
    }
}

public sealed class ApproveStaffLeaveCommandHandler(
    IStaffRepository staffRepository,
    IIdentityService identityService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ApproveStaffLeaveCommand, Result<StaffLeaveDto>>
{
    public async Task<Result<StaffLeaveDto>> Handle(ApproveStaffLeaveCommand request, CancellationToken cancellationToken)
    {
        var leave = await staffRepository.GetLeaveByIdAsync(request.Id, cancellationToken);
        if (leave == null)
            return Result<StaffLeaveDto>.Failure($"Leave record with ID '{request.Id}' was not found.");

        if (request.Approved)
        {
            leave.Approve();
        }
        else
        {
            leave.Reject(request.RejectionReason);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var staff = await staffRepository.GetProfileByIdAsync(leave.StaffId, cancellationToken);
        var staffName = "Unknown Staff";
        if (staff != null)
        {
            var userResult = await identityService.GetProfileAsync(staff.UserId, cancellationToken);
            if (userResult.IsSuccess)
            {
                staffName = userResult.Value!.FullName;
            }
        }

        var dto = new StaffLeaveDto(
            Id: leave.Id,
            StaffId: leave.StaffId,
            StaffName: staffName,
            StartDate: leave.StartDate,
            EndDate: leave.EndDate,
            Reason: leave.Reason,
            Status: leave.Status.ToString(),
            RejectionReason: leave.RejectionReason);

        return Result<StaffLeaveDto>.Success(dto);
    }
}
