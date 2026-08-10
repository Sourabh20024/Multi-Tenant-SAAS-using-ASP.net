using System;
using PGMS.Domain.Common;

namespace PGMS.Domain.Entities.Complaints;

/// <summary>
/// Resident feedback submitted after a complaint is resolved.
/// </summary>
public class ComplaintFeedback : BaseAuditableEntity
{
    public Guid ComplaintId { get; private set; }
    public int Rating { get; private set; }
    public string? Comments { get; private set; }

    // EF Core parameterless constructor
    private ComplaintFeedback() { }

    public static ComplaintFeedback Create(Guid complaintId, int rating, string? comments)
    {
        if (rating < 1 || rating > 5)
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5 stars.");

        return new ComplaintFeedback
        {
            Id = Guid.NewGuid(),
            ComplaintId = complaintId,
            Rating = rating,
            Comments = comments?.Trim()
        };
    }
}
