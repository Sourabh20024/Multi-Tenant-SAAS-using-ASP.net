namespace PGMS.Domain.Enums;

/// <summary>
/// Type of identification or verification document uploaded by a resident.
/// </summary>
public enum DocumentType
{
    Aadhaar = 0,
    PAN = 1,
    Passport = 2,
    DrivingLicense = 3,
    CollegeId = 4,
    EmployeeId = 5,
    Photograph = 6,
    Other = 7
}
