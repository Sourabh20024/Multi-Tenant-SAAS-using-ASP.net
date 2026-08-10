using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Visitors.Dtos;
using PGMS.Domain.Entities.Visitors;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Visitors.Commands;

// ──────────────────────────────────────────────────────────────────────────────
// REGISTER VISITOR COMMAND
// ──────────────────────────────────────────────────────────────────────────────
public sealed record RegisterVisitorCommand(
    string FullName,
    string MobileNumber,
    DocumentType GovtIdType,
    string GovtIdNumber,
    Guid ResidentId,
    Guid PropertyId,
    DateTime VisitDate,
    string Purpose
) : IRequest<Result<VisitorVisitDto>>;

public sealed class RegisterVisitorCommandValidator : AbstractValidator<RegisterVisitorCommand>
{
    public RegisterVisitorCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Visitor's full name is required.")
            .MinimumLength(2).WithMessage("Full name must be at least 2 characters.")
            .MaximumLength(150).WithMessage("Full name cannot exceed 150 characters.");

        RuleFor(x => x.MobileNumber)
            .NotEmpty().WithMessage("Mobile number is required.")
            .Matches(@"^\+?[0-9]{7,15}$").WithMessage("Mobile number is not valid.");

        RuleFor(x => x.GovtIdNumber)
            .NotEmpty().WithMessage("Government ID number is required.")
            .MaximumLength(50).WithMessage("Government ID number cannot exceed 50 characters.");

        RuleFor(x => x.ResidentId)
            .NotEmpty().WithMessage("Resident ID is required.");

        RuleFor(x => x.PropertyId)
            .NotEmpty().WithMessage("Property ID is required.");

        RuleFor(x => x.VisitDate)
            .GreaterThanOrEqualTo(DateTime.UtcNow.Date)
            .WithMessage("Visit date cannot be in the past.");

        RuleFor(x => x.Purpose)
            .NotEmpty().WithMessage("Purpose of visit is required.")
            .MaximumLength(500).WithMessage("Purpose cannot exceed 500 characters.");
    }
}

public sealed class RegisterVisitorCommandHandler(
    IVisitorRepository visitorRepository,
    IResidentRepository residentRepository,
    IPropertyRepository propertyRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RegisterVisitorCommand, Result<VisitorVisitDto>>
{
    public async Task<Result<VisitorVisitDto>> Handle(RegisterVisitorCommand request, CancellationToken cancellationToken)
    {
        // Verify resident exists in this tenant
        var resident = await residentRepository.GetByIdAsync(request.ResidentId, cancellationToken);
        if (resident == null)
            return Result<VisitorVisitDto>.Failure($"Resident with ID '{request.ResidentId}' was not found.");

        // Verify property exists in this tenant
        var property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);
        if (property == null)
            return Result<VisitorVisitDto>.Failure($"Property with ID '{request.PropertyId}' was not found.");

        // Check if visitor mobile is blacklisted in this tenant
        var blacklisted = await visitorRepository.GetBlacklistByMobileAsync(request.MobileNumber, cancellationToken);
        if (blacklisted != null && blacklisted.IsActive)
            return Result<VisitorVisitDto>.Failure($"Visitor with mobile number '{request.MobileNumber}' is blacklisted and cannot be invited.");

        // Find or create visitor record
        var visitor = await visitorRepository.GetVisitorByMobileAsync(request.MobileNumber, cancellationToken);
        if (visitor == null)
        {
            visitor = Visitor.Create(request.FullName, request.MobileNumber, request.GovtIdType, request.GovtIdNumber);
            visitorRepository.AddVisitor(visitor);
        }
        else if (visitor.IsBlacklisted)
        {
            return Result<VisitorVisitDto>.Failure("This visitor is blacklisted and cannot be invited.");
        }

        // Create visit
        var visit = VisitorVisit.Create(visitor.Id, request.ResidentId, request.PropertyId, request.VisitDate, request.Purpose);
        visitorRepository.AddVisit(visit);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = MapVisitToDto(visit, visitor, resident.FullName, property.Name, null);
        return Result<VisitorVisitDto>.Success(dto);
    }

    private static VisitorVisitDto MapVisitToDto(VisitorVisit visit, Visitor visitor, string residentName, string propertyName, VisitorPassDto? passDto) =>
        new(visit.Id, visitor.Id, visitor.FullName, visitor.MobileNumber,
            visit.ResidentId, residentName, visit.PropertyId, propertyName,
            visit.VisitDate, visit.Purpose, visit.CheckInTime, visit.CheckOutTime,
            visit.Status, visit.RejectionReason, passDto, visit.CreatedAt);
}

// ──────────────────────────────────────────────────────────────────────────────
// APPROVE VISITOR COMMAND
// ──────────────────────────────────────────────────────────────────────────────
public sealed record ApproveVisitorCommand(Guid VisitId) : IRequest<Result<VisitorPassDto>>;

public sealed class ApproveVisitorCommandValidator : AbstractValidator<ApproveVisitorCommand>
{
    public ApproveVisitorCommandValidator()
    {
        RuleFor(x => x.VisitId).NotEmpty().WithMessage("Visit ID is required.");
    }
}

public sealed class ApproveVisitorCommandHandler(
    IVisitorRepository visitorRepository,
    ICurrentUserService currentUserService,
    IResidentRepository residentRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ApproveVisitorCommand, Result<VisitorPassDto>>
{
    public async Task<Result<VisitorPassDto>> Handle(ApproveVisitorCommand request, CancellationToken cancellationToken)
    {
        var visit = await visitorRepository.GetVisitByIdAsync(request.VisitId, cancellationToken);
        if (visit == null)
            return Result<VisitorPassDto>.Failure($"Visitor visit with ID '{request.VisitId}' was not found.");

        // If the current user is a Tenant, verify they own this visit (by ResidentId)
        if (currentUserService.IsInRole("Tenant"))
        {
            var userEmail = currentUserService.Email;
            var residents = await residentRepository.GetPagedAsync(1, 100, propertyId: null, searchTerm: userEmail, cancellationToken: cancellationToken);
            var resident = residents.Items.FirstOrDefault(r => r.Email != null && r.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (resident == null || resident.Id != visit.ResidentId)
                return Result<VisitorPassDto>.Failure("You are not authorized to approve this visit request.");
        }

        // Check if already has a pass
        var existingPass = await visitorRepository.GetPassByVisitIdAsync(visit.Id, cancellationToken);
        if (existingPass != null)
            return Result<VisitorPassDto>.Failure("A pass has already been generated for this visit.");

        visit.Approve();

        // Generate pass valid until end of visit day
        var expireAt = visit.VisitDate.Date.AddDays(1).AddSeconds(-1);
        var pass = VisitorPass.Create(visit.Id, expireAt);
        visitorRepository.AddPass(pass);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var passDto = new VisitorPassDto(pass.Id, pass.VisitorVisitId, pass.PassCode, pass.QRCodeUrl, pass.ExpireAt, pass.IsUsed);
        return Result<VisitorPassDto>.Success(passDto);
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// REJECT VISITOR COMMAND
// ──────────────────────────────────────────────────────────────────────────────
public sealed record RejectVisitorCommand(Guid VisitId, string Reason) : IRequest<Result>;

public sealed class RejectVisitorCommandValidator : AbstractValidator<RejectVisitorCommand>
{
    public RejectVisitorCommandValidator()
    {
        RuleFor(x => x.VisitId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class RejectVisitorCommandHandler(
    IVisitorRepository visitorRepository,
    ICurrentUserService currentUserService,
    IResidentRepository residentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RejectVisitorCommand, Result>
{
    public async Task<Result> Handle(RejectVisitorCommand request, CancellationToken cancellationToken)
    {
        var visit = await visitorRepository.GetVisitByIdAsync(request.VisitId, cancellationToken);
        if (visit == null)
            return Result.Failure($"Visitor visit with ID '{request.VisitId}' was not found.");

        if (currentUserService.IsInRole("Tenant"))
        {
            var userEmail = currentUserService.Email;
            var residents = await residentRepository.GetPagedAsync(1, 100, propertyId: null, searchTerm: userEmail, cancellationToken: cancellationToken);
            var resident = residents.Items.FirstOrDefault(r => r.Email != null && r.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (resident == null || resident.Id != visit.ResidentId)
                return Result.Failure("You are not authorized to reject this visit request.");
        }

        visit.Reject(request.Reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// CHECK IN VISITOR COMMAND
// ──────────────────────────────────────────────────────────────────────────────
public sealed record CheckInVisitorCommand(string PassCode) : IRequest<Result<VisitorVisitDto>>;

public sealed class CheckInVisitorCommandValidator : AbstractValidator<CheckInVisitorCommand>
{
    public CheckInVisitorCommandValidator()
    {
        RuleFor(x => x.PassCode)
            .NotEmpty().WithMessage("Pass code is required.")
            .Length(6).WithMessage("Pass code must be exactly 6 digits.");
    }
}

public sealed class CheckInVisitorCommandHandler(
    IVisitorRepository visitorRepository,
    IResidentRepository residentRepository,
    IPropertyRepository propertyRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CheckInVisitorCommand, Result<VisitorVisitDto>>
{
    public async Task<Result<VisitorVisitDto>> Handle(CheckInVisitorCommand request, CancellationToken cancellationToken)
    {
        var utcNow = dateTimeProvider.UtcNow;

        var pass = await visitorRepository.GetPassByCodeAsync(request.PassCode, cancellationToken);
        if (pass == null)
            return Result<VisitorVisitDto>.Failure("Invalid pass code. No matching visitor pass found.");

        if (!pass.IsValid(utcNow))
            return Result<VisitorVisitDto>.Failure("This pass code has expired or has already been used.");

        var visit = await visitorRepository.GetVisitByIdAsync(pass.VisitorVisitId, cancellationToken);
        if (visit == null)
            return Result<VisitorVisitDto>.Failure("Associated visit record not found.");

        var visitor = await visitorRepository.GetByIdAsync(visit.VisitorId, cancellationToken);
        if (visitor == null)
            return Result<VisitorVisitDto>.Failure("Visitor record not found.");

        if (visitor.IsBlacklisted)
            return Result<VisitorVisitDto>.Failure("Cannot check in a blacklisted visitor.");

        // Also check the global blacklist by mobile
        var blacklisted = await visitorRepository.GetBlacklistByMobileAsync(visitor.MobileNumber, cancellationToken);
        if (blacklisted != null && blacklisted.IsActive)
            return Result<VisitorVisitDto>.Failure("Cannot check in a blacklisted visitor.");

        visit.CheckIn(utcNow);
        pass.MarkAsUsed();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var resident = await residentRepository.GetByIdAsync(visit.ResidentId, cancellationToken);
        var property = await propertyRepository.GetByIdAsync(visit.PropertyId, cancellationToken);
        var passDto = new VisitorPassDto(pass.Id, pass.VisitorVisitId, pass.PassCode, pass.QRCodeUrl, pass.ExpireAt, pass.IsUsed);
        var dto = new VisitorVisitDto(visit.Id, visitor.Id, visitor.FullName, visitor.MobileNumber,
            visit.ResidentId, resident?.FullName ?? "Unknown", visit.PropertyId, property?.Name ?? "Unknown",
            visit.VisitDate, visit.Purpose, visit.CheckInTime, visit.CheckOutTime,
            visit.Status, visit.RejectionReason, passDto, visit.CreatedAt);

        return Result<VisitorVisitDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// CHECK OUT VISITOR COMMAND
// ──────────────────────────────────────────────────────────────────────────────
public sealed record CheckOutVisitorCommand(Guid VisitId) : IRequest<Result>;

public sealed class CheckOutVisitorCommandValidator : AbstractValidator<CheckOutVisitorCommand>
{
    public CheckOutVisitorCommandValidator()
    {
        RuleFor(x => x.VisitId).NotEmpty().WithMessage("Visit ID is required.");
    }
}

public sealed class CheckOutVisitorCommandHandler(
    IVisitorRepository visitorRepository,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CheckOutVisitorCommand, Result>
{
    public async Task<Result> Handle(CheckOutVisitorCommand request, CancellationToken cancellationToken)
    {
        var visit = await visitorRepository.GetVisitByIdAsync(request.VisitId, cancellationToken);
        if (visit == null)
            return Result.Failure($"Visit with ID '{request.VisitId}' was not found.");

        visit.CheckOut(dateTimeProvider.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// BLACKLIST VISITOR COMMAND
// ──────────────────────────────────────────────────────────────────────────────
public sealed record BlacklistVisitorCommand(Guid VisitorId, string Reason) : IRequest<Result>;

public sealed class BlacklistVisitorCommandValidator : AbstractValidator<BlacklistVisitorCommand>
{
    public BlacklistVisitorCommandValidator()
    {
        RuleFor(x => x.VisitorId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class BlacklistVisitorCommandHandler(
    IVisitorRepository visitorRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<BlacklistVisitorCommand, Result>
{
    public async Task<Result> Handle(BlacklistVisitorCommand request, CancellationToken cancellationToken)
    {
        var visitor = await visitorRepository.GetByIdAsync(request.VisitorId, cancellationToken);
        if (visitor == null)
            return Result.Failure($"Visitor with ID '{request.VisitorId}' was not found.");

        if (visitor.IsBlacklisted)
            return Result.Failure("Visitor is already blacklisted.");

        visitor.Blacklist(request.Reason);

        // Also add to the global blacklist table for mobile-based lookup during check-in attempts
        var existingEntry = await visitorRepository.GetBlacklistByMobileAsync(visitor.MobileNumber, cancellationToken);
        if (existingEntry == null)
        {
            var entry = VisitorBlacklist.Create(visitor.MobileNumber, request.Reason);
            visitorRepository.AddBlacklist(entry);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
