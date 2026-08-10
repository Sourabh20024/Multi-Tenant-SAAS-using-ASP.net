namespace PGMS.Application.Common.Interfaces;

/// <summary>Notification channels supported by the platform.</summary>
public enum NotificationChannel { Email, Sms, WhatsApp, Push, InApp }

/// <summary>Request to send a notification via one or more channels.</summary>
public sealed record NotificationRequest(
    Guid RecipientUserId,
    string TemplateName,
    IDictionary<string, string> Variables,
    IReadOnlyList<NotificationChannel> Channels);

/// <summary>Orchestrates multi-channel notification delivery.</summary>
public interface INotificationService
{
    Task SendAsync(NotificationRequest request, CancellationToken cancellationToken = default);
}
