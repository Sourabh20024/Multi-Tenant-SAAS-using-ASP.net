using Microsoft.Extensions.Logging;
using PGMS.Application.Common.Interfaces;

namespace PGMS.Infrastructure.Services;

/// <summary>
/// Notification orchestration stub.
/// Full multi-channel implementation (Email, SMS, WhatsApp, Push, In-App) in Phase 11.
/// </summary>
public sealed class NotificationService(
    IEmailService emailService,
    ISmsService smsService,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task SendAsync(NotificationRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "NOTIFICATION (stub): RecipientId={RecipientId} Template={Template} Channels={Channels}",
            request.RecipientUserId, request.TemplateName,
            string.Join(",", request.Channels));

        await Task.CompletedTask;
    }
}
