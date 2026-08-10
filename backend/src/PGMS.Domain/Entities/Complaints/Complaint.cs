using System;
using System.Collections.Generic;
using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Complaints;

/// <summary>
/// Represents a resident's complaint about a property issue (e.g. plumbing, internet, cleaning).
/// </summary>
public class Complaint : BaseAuditableEntity
{
    public string ComplaintNumber { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public ComplaintPriority Priority { get; private set; } = ComplaintPriority.Low;
    public ComplaintStatus Status { get; private set; } = ComplaintStatus.New;
    public Guid ResidentId { get; private set; }
    public Guid PropertyId { get; private set; }
    public Guid? AssignedStaffId { get; private set; }
    public string? ResolutionSummary { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public DateTime? SlaExpirationDate { get; private set; }

    private readonly List<ComplaintNote> _notes = [];
    public IReadOnlyCollection<ComplaintNote> Notes => _notes.AsReadOnly();
    
    public ComplaintFeedback? Feedback { get; private set; }

    // EF Core parameterless constructor
    private Complaint() { }

    public static Complaint Create(
        string title,
        string description,
        string category,
        Guid residentId,
        Guid propertyId,
        string complaintNumber,
        ComplaintPriority priority = ComplaintPriority.Low)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(complaintNumber);
        
        return new Complaint
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description.Trim(),
            Category = category.Trim(),
            ResidentId = residentId,
            PropertyId = propertyId,
            ComplaintNumber = complaintNumber,
            Priority = priority,
            Status = ComplaintStatus.New,
            SlaExpirationDate = GetDefaultSlaDate(priority)
        };
    }

    private static DateTime GetDefaultSlaDate(ComplaintPriority priority)
    {
        var now = DateTime.UtcNow;
        return priority switch
        {
            ComplaintPriority.Critical => now.AddHours(4),
            ComplaintPriority.High => now.AddHours(24),
            ComplaintPriority.Medium => now.AddDays(3),
            ComplaintPriority.Low => now.AddDays(7),
            _ => now.AddDays(7)
        };
    }

    public void Assign(Guid staffId, ComplaintPriority priority)
    {
        AssignedStaffId = staffId;
        Priority = priority;
        Status = ComplaintStatus.Assigned;
        SlaExpirationDate = GetDefaultSlaDate(priority);
    }

    public void UpdateStatus(ComplaintStatus status)
    {
        if (Status == ComplaintStatus.Closed)
            throw new InvalidOperationException("Cannot update status of a closed complaint.");

        Status = status;
    }

    public void Resolve(string summary)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(summary);
        
        if (Status == ComplaintStatus.Closed)
            throw new InvalidOperationException("Cannot resolve a closed complaint.");

        ResolutionSummary = summary.Trim();
        ResolvedAt = DateTime.UtcNow;
        Status = ComplaintStatus.Resolved;
    }

    public void Close()
    {
        if (Status != ComplaintStatus.Resolved)
            throw new InvalidOperationException("Cannot close a complaint that is not resolved.");

        Status = ComplaintStatus.Closed;
    }

    public void Escalate()
    {
        if (Status == ComplaintStatus.Closed || Status == ComplaintStatus.Resolved)
            throw new InvalidOperationException("Cannot escalate a resolved or closed complaint.");

        Status = ComplaintStatus.Escalated;
    }

    public void SubmitFeedback(ComplaintFeedback feedback)
    {
        if (Status != ComplaintStatus.Resolved && Status != ComplaintStatus.Closed)
            throw new InvalidOperationException("Feedback can only be submitted after resolution.");

        Feedback = feedback;
    }

    public void AddNote(ComplaintNote note)
    {
        _notes.Add(note);
    }
}
