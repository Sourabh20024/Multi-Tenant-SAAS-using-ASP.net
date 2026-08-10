namespace PGMS.Shared.Exceptions;

/// <summary>
/// Thrown when the caller is not authenticated.
/// Maps to HTTP 401 Unauthorized in the global exception handler.
/// </summary>
public sealed class UnauthorizedException : Exception
{
    public UnauthorizedException()
        : base("Authentication is required to perform this action.") { }

    public UnauthorizedException(string message) : base(message) { }
}
