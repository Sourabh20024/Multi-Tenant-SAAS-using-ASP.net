namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Provides information about the currently logged-in user.
/// Resolved from the JWT bearer token — never from request bodies.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>The authenticated user's ID. Null if not authenticated.</summary>
    Guid? UserId { get; }

    /// <summary>The authenticated user's email address.</summary>
    string? Email { get; }

    /// <summary>True if the current request is authenticated.</summary>
    bool IsAuthenticated { get; }

    /// <summary>All roles the current user holds.</summary>
    IReadOnlyList<string> Roles { get; }

    /// <summary>Returns true if the user has the given role.</summary>
    bool IsInRole(string role);
}
