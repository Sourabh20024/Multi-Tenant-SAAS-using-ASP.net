using PGMS.Application.Common.Interfaces;

namespace PGMS.Infrastructure.Services;

/// <summary>
/// Wraps DateTimeOffset.UtcNow to allow deterministic timestamps in unit tests.
/// Always inject IDateTimeProvider — never use DateTime.UtcNow directly in application code.
/// </summary>
public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
