namespace PGMS.Shared.Exceptions;

/// <summary>
/// Thrown when a conflict occurs (duplicate resource, constraint violation, etc.)
/// Maps to HTTP 409 Conflict in the global exception handler.
/// </summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
