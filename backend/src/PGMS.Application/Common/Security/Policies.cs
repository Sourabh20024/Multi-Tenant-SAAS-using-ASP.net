namespace PGMS.Application.Common.Security;

/// <summary>
/// Authorization policy names used by [Authorize(Policy = "...")] attributes.
/// Register these in Program.cs via builder.Services.AddAuthorization(options => ...).
/// </summary>
public static class Policies
{
    public const string RequireSuperAdmin = "RequireSuperAdmin";
    public const string RequirePgOwner = "RequirePgOwner";
    public const string RequireManagement = "RequireManagement";
    public const string RequireFinanceAccess = "RequireFinanceAccess";
    public const string RequireStaffOrAbove = "RequireStaffOrAbove";
    public const string RequireTenantUser = "RequireTenantUser";
}
