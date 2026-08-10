using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Residents;

/// <summary>
/// A document uploaded by or for a resident.
/// </summary>
public class ResidentDocument : BaseAuditableEntity
{
    public Guid ResidentId { get; private set; }
    public DocumentType DocumentType { get; private set; }
    public string FileName { get; private set; } = default!;
    public string FileUrl { get; private set; } = default!;
    public string VerificationStatus { get; private set; } = "Pending"; // Pending, Verified, Rejected

    // Navigation
    public Resident? Resident { get; private set; }

    // EF Core constructor
    private ResidentDocument() { }

    public static ResidentDocument Create(
        Guid residentId,
        DocumentType documentType,
        string fileName,
        string fileUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileUrl);

        return new ResidentDocument
        {
            ResidentId = residentId,
            DocumentType = documentType,
            FileName = fileName.Trim(),
            FileUrl = fileUrl.Trim(),
            VerificationStatus = "Pending"
        };
    }

    public void Verify()
    {
        VerificationStatus = "Verified";
    }

    public void Reject()
    {
        VerificationStatus = "Rejected";
    }
}
