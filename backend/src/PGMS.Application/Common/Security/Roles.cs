namespace PGMS.Application.Common.Security;

/// <summary>
/// Platform-wide role constants.
/// Roles must match exactly what is stored in AspNetCore Identity and embedded in JWT claims.
/// </summary>
public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string PgOwner = "PgOwner";
    public const string PropertyManager = "PropertyManager";
    public const string Warden = "Warden";
    public const string Staff = "Staff";
    public const string Tenant = "Tenant";
    public const string Visitor = "Visitor";

    /// <summary>All roles that can manage a property (owners + managers + wardens).</summary>
    public static readonly string[] ManagementRoles = [PgOwner, PropertyManager, Warden];

    /// <summary>Roles that can view financial data.</summary>
    public static readonly string[] FinanceRoles = [SuperAdmin, PgOwner, PropertyManager];
}
