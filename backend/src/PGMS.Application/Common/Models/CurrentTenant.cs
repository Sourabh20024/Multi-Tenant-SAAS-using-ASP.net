namespace PGMS.Application.Common.Models;

/// <summary>Represents the current tenant context resolved from JWT claims.</summary>
public sealed class CurrentTenant
{
    public Guid Id { get; init; }
    public string Slug { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}
