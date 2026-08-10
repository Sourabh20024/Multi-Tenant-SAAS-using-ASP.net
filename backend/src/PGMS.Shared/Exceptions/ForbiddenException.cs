namespace PGMS.Shared.Exceptions;

/// <summary>
/// Thrown when an authenticated user attempts to perform an action they are not authorized for.
/// Maps to HTTP 403 Forbidden in the global exception handler.
/// </summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException()
        : base("You do not have permission to perform this action.") { }

    public ForbiddenException(string message)
        : base(message) { }
}
