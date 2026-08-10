namespace PGMS.Infrastructure.Configuration;

/// <summary>Strongly-typed settings for email delivery. Maps to appsettings.json: Infrastructure:Email</summary>
public sealed class EmailSettings
{
    public const string Section = "Infrastructure:Email";
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 587;
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FromAddress { get; init; } = string.Empty;
    public string FromName { get; init; } = "PG Management";
    public bool UseSsl { get; init; } = true;
}
