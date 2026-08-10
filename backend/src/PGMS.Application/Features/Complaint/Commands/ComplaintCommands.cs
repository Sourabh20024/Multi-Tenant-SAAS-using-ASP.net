using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Application.Features.Complaint.Dtos;
using PGMS.Domain.Entities.Complaints;
using PGMS.Domain.Enums;
using PGMS.Shared.Result;
using PGMS.Shared.Exceptions;

namespace PGMS.Application.Features.Complaint.Commands;

// ──────────────────────────────────────────────────────────────────────────────
// CREATE COMPLAINT
// ──────────────────────────────────────────────────────────────────────────────
public sealed record CreateComplaintCommand(
    string Title,
    string Description,
    string Category,
    Guid PropertyId,
    ComplaintPriority Priority = ComplaintPriority.Low,
    Guid? ResidentId = null
) : IRequest<Result<ComplaintDto>>;

public sealed class CreateComplaintCommandValidator : AbstractValidator<CreateComplaintCommand>
{
    public CreateComplaintCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MinimumLength(5).WithMessage("Title must be at least 5 characters.")
            .MaximumLength(150).WithMessage("Title cannot exceed 150 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(2000).WithMessage("Description cannot exceed 2000 characters.");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Category is required.")
            .MaximumLength(100).WithMessage("Category cannot exceed 100 characters.");

        RuleFor(x => x.PropertyId)
            .NotEmpty().WithMessage("Property ID is required.");
    }
}

public sealed class CreateComplaintCommandHandler(
    IComplaintRepository complaintRepository,
    IPropertyRepository propertyRepository,
    IResidentRepository residentRepository,
    ICurrentUserService currentUserService,
    IIdentityService identityService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateComplaintCommand, Result<ComplaintDto>>
{
    public async Task<Result<ComplaintDto>> Handle(CreateComplaintCommand request, CancellationToken cancellationToken)
    {
        var property = await propertyRepository.GetByIdAsync(request.PropertyId, cancellationToken);
        if (property == null)
            return Result<ComplaintDto>.Failure($"Property with ID '{request.PropertyId}' was not found.");

        Guid resolvedResidentId;

        if (currentUserService.IsInRole("Tenant"))
        {
            // Resolve resident by current user's email
            var userEmail = currentUserService.Email;
            if (string.IsNullOrEmpty(userEmail))
                return Result<ComplaintDto>.Failure("User email context not found.");

            // Standard query filter handles tenant scope
            var residents = await residentRepository.GetPagedAsync(1, 100, propertyId: request.PropertyId, searchTerm: userEmail, cancellationToken: cancellationToken);
            var resident = residents.Items.FirstOrDefault(r => r.Email != null && r.Email.Equals(userEmail, StringComparison.OrdinalIgnoreCase));
            if (resident == null)
                return Result<ComplaintDto>.Failure("Resident profile not found for the authenticated user.");

            resolvedResidentId = resident.Id;
        }
        else
        {
            if (!request.ResidentId.HasValue)
                return Result<ComplaintDto>.Failure("Resident ID is required when creating on behalf of a resident.");

            var resident = await residentRepository.GetByIdAsync(request.ResidentId.Value, cancellationToken);
            if (resident == null)
                return Result<ComplaintDto>.Failure($"Resident with ID '{request.ResidentId.Value}' was not found.");

            resolvedResidentId = resident.Id;
        }

        var complaintNumber = await complaintRepository.GetNextComplaintNumberAsync(cancellationToken);
        var complaint = Domain.Entities.Complaints.Complaint.Create(
            title: request.Title,
            description: request.Description,
            category: request.Category,
            residentId: resolvedResidentId,
            propertyId: request.PropertyId,
            complaintNumber: complaintNumber,
            priority: request.Priority
        );

        complaintRepository.Add(complaint);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = await MapToDtoHelper.MapToDtoAsync(complaint, residentRepository, propertyRepository, identityService, cancellationToken);
        return Result<ComplaintDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// ASSIGN COMPLAINT
// ──────────────────────────────────────────────────────────────────────────────
public sealed record AssignComplaintCommand(
    Guid ComplaintId,
    Guid StaffId,
    ComplaintPriority Priority
) : IRequest<Result>;

public sealed class AssignComplaintCommandValidator : AbstractValidator<AssignComplaintCommand>
{
    public AssignComplaintCommandValidator()
    {
        RuleFor(x => x.ComplaintId).NotEmpty();
        RuleFor(x => x.StaffId).NotEmpty();
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public sealed class AssignComplaintCommandHandler(
    IComplaintRepository complaintRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<AssignComplaintCommand, Result>
{
    public async Task<Result> Handle(AssignComplaintCommand request, CancellationToken cancellationToken)
    {
        var complaint = await complaintRepository.GetByIdAsync(request.ComplaintId, cancellationToken);
        if (complaint == null)
        {
            var exists = await complaintRepository.GetByIdIgnoreFiltersAsync(request.ComplaintId, cancellationToken);
            if (exists != null)
                throw new ForbiddenException("Access to this complaint is forbidden.");

            return Result.Failure($"Complaint with ID '{request.ComplaintId}' was not found.");
        }

        complaint.Assign(request.StaffId, request.Priority);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        return Result.Success();
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// UPDATE STATUS
// ──────────────────────────────────────────────────────────────────────────────
public sealed record UpdateComplaintStatusCommand(
    Guid ComplaintId,
    ComplaintStatus Status,
    string? ResolutionSummary = null
) : IRequest<Result>;

public sealed class UpdateComplaintStatusCommandValidator : AbstractValidator<UpdateComplaintStatusCommand>
{
    public UpdateComplaintStatusCommandValidator()
    {
        RuleFor(x => x.ComplaintId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
    }
}

public sealed class UpdateComplaintStatusCommandHandler(
    IComplaintRepository complaintRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateComplaintStatusCommand, Result>
{
    public async Task<Result> Handle(UpdateComplaintStatusCommand request, CancellationToken cancellationToken)
    {
        var complaint = await complaintRepository.GetByIdAsync(request.ComplaintId, cancellationToken);
        if (complaint == null)
        {
            var exists = await complaintRepository.GetByIdIgnoreFiltersAsync(request.ComplaintId, cancellationToken);
            if (exists != null)
                throw new ForbiddenException("Access to this complaint is forbidden.");

            return Result.Failure($"Complaint with ID '{request.ComplaintId}' was not found.");
        }

        if (request.Status == ComplaintStatus.Resolved)
        {
            if (string.IsNullOrWhiteSpace(request.ResolutionSummary))
                return Result.Failure("Resolution summary is required when resolving a complaint.");

            complaint.Resolve(request.ResolutionSummary);
        }
        else if (request.Status == ComplaintStatus.Closed)
        {
            complaint.Close();
        }
        else if (request.Status == ComplaintStatus.Escalated)
        {
            complaint.Escalate();
        }
        else
        {
            complaint.UpdateStatus(request.Status);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// ADD COMPLAINT NOTE
// ──────────────────────────────────────────────────────────────────────────────
public sealed record AddComplaintNoteCommand(
    Guid ComplaintId,
    string NoteText,
    bool IsInternalOnly = true
) : IRequest<Result<ComplaintNoteDto>>;

public sealed class AddComplaintNoteCommandValidator : AbstractValidator<AddComplaintNoteCommand>
{
    public AddComplaintNoteCommandValidator()
    {
        RuleFor(x => x.ComplaintId).NotEmpty();
        RuleFor(x => x.NoteText)
            .NotEmpty().WithMessage("Note text is required.")
            .MaximumLength(2000).WithMessage("Note text cannot exceed 2000 characters.");
    }
}

public sealed class AddComplaintNoteCommandHandler(
    IComplaintRepository complaintRepository,
    ICurrentUserService currentUserService,
    IIdentityService identityService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<AddComplaintNoteCommand, Result<ComplaintNoteDto>>
{
    public async Task<Result<ComplaintNoteDto>> Handle(AddComplaintNoteCommand request, CancellationToken cancellationToken)
    {
        var complaint = await complaintRepository.GetByIdAsync(request.ComplaintId, cancellationToken);
        if (complaint == null)
        {
            var exists = await complaintRepository.GetByIdIgnoreFiltersAsync(request.ComplaintId, cancellationToken);
            if (exists != null)
                throw new ForbiddenException("Access to this complaint is forbidden.");

            return Result<ComplaintNoteDto>.Failure($"Complaint with ID '{request.ComplaintId}' was not found.");
        }

        var staffId = currentUserService.UserId ?? Guid.Empty;
        var note = ComplaintNote.Create(complaint.Id, staffId, request.NoteText, request.IsInternalOnly);
        
        complaint.AddNote(note);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var staffProfile = await identityService.GetProfileAsync(staffId, cancellationToken);
        var staffName = staffProfile.IsSuccess ? $"{staffProfile.Value.FirstName} {staffProfile.Value.LastName}".Trim() : "Staff";

        var dto = new ComplaintNoteDto(
            note.Id,
            note.ComplaintId,
            note.StaffId,
            staffName,
            note.NoteText,
            note.IsInternalOnly,
            note.CreatedAt);

        return Result<ComplaintNoteDto>.Success(dto);
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// SUBMIT FEEDBACK
// ──────────────────────────────────────────────────────────────────────────────
public sealed record SubmitComplaintFeedbackCommand(
    Guid ComplaintId,
    int Rating,
    string? Comments
) : IRequest<Result<ComplaintFeedbackDto>>;

public sealed class SubmitComplaintFeedbackCommandValidator : AbstractValidator<SubmitComplaintFeedbackCommand>
{
    public SubmitComplaintFeedbackCommandValidator()
    {
        RuleFor(x => x.ComplaintId).NotEmpty();
        RuleFor(x => x.Rating)
            .InclusiveBetween(1, 5).WithMessage("Rating must be between 1 and 5 stars.");
    }
}

public sealed class SubmitComplaintFeedbackCommandHandler(
    IComplaintRepository complaintRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SubmitComplaintFeedbackCommand, Result<ComplaintFeedbackDto>>
{
    public async Task<Result<ComplaintFeedbackDto>> Handle(SubmitComplaintFeedbackCommand request, CancellationToken cancellationToken)
    {
        var complaint = await complaintRepository.GetByIdAsync(request.ComplaintId, cancellationToken);
        if (complaint == null)
        {
            var exists = await complaintRepository.GetByIdIgnoreFiltersAsync(request.ComplaintId, cancellationToken);
            if (exists != null)
                throw new ForbiddenException("Access to this complaint is forbidden.");

            return Result<ComplaintFeedbackDto>.Failure($"Complaint with ID '{request.ComplaintId}' was not found.");
        }

        var feedback = ComplaintFeedback.Create(complaint.Id, request.Rating, request.Comments);
        complaint.SubmitFeedback(feedback);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = new ComplaintFeedbackDto(feedback.Id, feedback.ComplaintId, feedback.Rating, feedback.Comments, feedback.CreatedAt);
        return Result<ComplaintFeedbackDto>.Success(dto);
    }
}

// Helper stub for mapping
public static class MapToDtoHelper
{
    public static async Task<ComplaintDto> MapToDtoAsync(
        Domain.Entities.Complaints.Complaint complaint,
        IResidentRepository residentRepo,
        IPropertyRepository propertyRepo,
        IIdentityService identityService,
        CancellationToken cancellationToken)
    {
        var resident = await residentRepo.GetByIdAsync(complaint.ResidentId, cancellationToken);
        var property = await propertyRepo.GetByIdAsync(complaint.PropertyId, cancellationToken);

        string? assignedStaffName = null;
        if (complaint.AssignedStaffId.HasValue)
        {
            var staffProfile = await identityService.GetProfileAsync(complaint.AssignedStaffId.Value, cancellationToken);
            if (staffProfile.IsSuccess)
                assignedStaffName = $"{staffProfile.Value.FirstName} {staffProfile.Value.LastName}".Trim();
        }

        var notesList = new List<ComplaintNoteDto>();
        if (complaint.Notes != null)
        {
            foreach (var note in complaint.Notes)
            {
                var staffProfile = await identityService.GetProfileAsync(note.StaffId, cancellationToken);
                var noteStaff = staffProfile.IsSuccess ? $"{staffProfile.Value.FirstName} {staffProfile.Value.LastName}".Trim() : "Staff";
                notesList.Add(new ComplaintNoteDto(note.Id, note.ComplaintId, note.StaffId, noteStaff, note.NoteText, note.IsInternalOnly, note.CreatedAt));
            }
        }

        ComplaintFeedbackDto? fbDto = null;
        if (complaint.Feedback != null)
        {
            fbDto = new ComplaintFeedbackDto(
                complaint.Feedback.Id,
                complaint.Feedback.ComplaintId,
                complaint.Feedback.Rating,
                complaint.Feedback.Comments,
                complaint.Feedback.CreatedAt);
        }

        return new ComplaintDto(
            complaint.Id,
            complaint.ComplaintNumber,
            complaint.Title,
            complaint.Description,
            complaint.Category,
            complaint.Priority,
            complaint.Status,
            complaint.ResidentId,
            resident?.FullName ?? "Unknown",
            complaint.PropertyId,
            property?.Name ?? "Unknown",
            complaint.AssignedStaffId,
            assignedStaffName,
            complaint.ResolutionSummary,
            complaint.ResolvedAt,
            complaint.SlaExpirationDate,
            complaint.CreatedAt,
            notesList,
            fbDto);
    }
}
