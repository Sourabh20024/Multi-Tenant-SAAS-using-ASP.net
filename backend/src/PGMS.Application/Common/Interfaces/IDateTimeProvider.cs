namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Abstracts date/time provision for testability.
/// Never use DateTime.UtcNow directly in application code — always inject this service.
/// </summary>
public interface IDateTimeProvider
{
    /// <summary>Current UTC date and time.</summary>
    DateTimeOffset UtcNow { get; }
}
