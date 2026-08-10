namespace PGMS.Application.Common.Security;

/// <summary>
/// Fine-grained permission constants used for claim-based authorization.
/// Format: resource:action (e.g., "properties:read", "billing:write")
/// </summary>
public static class Permissions
{
    // Properties
    public const string PropertiesRead = "properties:read";
    public const string PropertiesWrite = "properties:write";
    public const string PropertiesDelete = "properties:delete";

    // Residents
    public const string ResidentsRead = "residents:read";
    public const string ResidentsWrite = "residents:write";
    public const string ResidentsDelete = "residents:delete";

    // Bookings
    public const string BookingsRead = "bookings:read";
    public const string BookingsWrite = "bookings:write";
    public const string BookingsApprove = "bookings:approve";

    // Billing
    public const string BillingRead = "billing:read";
    public const string BillingWrite = "billing:write";

    // Complaints
    public const string ComplaintsRead = "complaints:read";
    public const string ComplaintsWrite = "complaints:write";
    public const string ComplaintsAssign = "complaints:assign";

    // Visitors
    public const string VisitorsRead = "visitors:read";
    public const string VisitorsWrite = "visitors:write";
    public const string VisitorsApprove = "visitors:approve";

    // Staff
    public const string StaffRead = "staff:read";
    public const string StaffWrite = "staff:write";

    // Reports
    public const string ReportsRead = "reports:read";
    public const string ReportsExport = "reports:export";

    // Administration
    public const string AdminFull = "admin:full";
    public const string TenantsManage = "tenants:manage";
}
