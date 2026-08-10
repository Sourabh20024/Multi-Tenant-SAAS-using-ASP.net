namespace PGMS.Application.Common.Interfaces;

/// <summary>Email request model.</summary>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string? PlainBody = null,
    IReadOnlyList<string>? Cc = null);

/// <summary>Abstraction over email delivery (SMTP / SendGrid / SES).</summary>
public interface IEmailService
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
