namespace PGMS.Shared.Exceptions;

/// <summary>
/// Thrown when FluentValidation or business-rule validation fails.
/// Maps to HTTP 400 Bad Request with validation error details.
/// </summary>
public sealed class ValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException()
        : base("One or more validation failures have occurred.")
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationException(IEnumerable<ValidationError> failures)
        : base("One or more validation failures have occurred.")
    {
        Errors = failures
            .GroupBy(f => f.PropertyName, f => f.ErrorMessage)
            .ToDictionary(g => g.Key, g => g.ToArray());
    }
}

/// <summary>Represents a single validation error for a property.</summary>
public sealed record ValidationError(string PropertyName, string ErrorMessage);
