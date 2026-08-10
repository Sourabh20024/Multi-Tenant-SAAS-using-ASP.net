namespace PGMS.Application.Common.Models;

/// <summary>Represents the currently authenticated user in the application layer.</summary>
public sealed class CurrentUser
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public IReadOnlyList<string> Roles { get; init; } = [];
}
