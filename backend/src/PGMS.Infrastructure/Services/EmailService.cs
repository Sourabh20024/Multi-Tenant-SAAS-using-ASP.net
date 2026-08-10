using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PGMS.Application.Common.Interfaces;
using PGMS.Infrastructure.Configuration;

namespace PGMS.Infrastructure.Services;

/// <summary>
/// Email delivery service using SMTP.
/// Configure via appsettings: Infrastructure:Email section.
/// For production, swap out SmtpClient for a dedicated provider (SendGrid, SES, Postmark).
/// </summary>
public sealed class EmailService(
    IOptions<EmailSettings> options,
    ILogger<EmailService> logger) : IEmailService
{
    private readonly EmailSettings _settings = options.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        // Phase 0: Logging stub — full SMTP implementation in Phase 11 (Notifications).
        logger.LogInformation(
            "EMAIL (stub): To={To} Subject={Subject} — configure SMTP in Phase 11.",
            message.To, message.Subject);

        await Task.CompletedTask;
    }
}
