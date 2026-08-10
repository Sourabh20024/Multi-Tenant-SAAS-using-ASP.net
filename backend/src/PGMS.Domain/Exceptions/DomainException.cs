namespace PGMS.Domain.Exceptions;

/// <summary>
/// Thrown when a domain rule or business invariant is violated.
/// Maps to HTTP 400 Bad Request in the global exception handler.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception innerException) : base(message, innerException) { }
}
