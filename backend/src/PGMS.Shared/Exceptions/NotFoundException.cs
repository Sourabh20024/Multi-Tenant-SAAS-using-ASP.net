namespace PGMS.Shared.Exceptions;

/// <summary>
/// Thrown when a requested resource cannot be found.
/// Maps to HTTP 404 Not Found in the global exception handler.
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string name, object key)
        : base($"'{name}' with id '{key}' was not found.") { }

    public NotFoundException(string message)
        : base(message) { }
}
