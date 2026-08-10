using Microsoft.Extensions.Logging;
using PGMS.Application.Common.Interfaces;

namespace PGMS.Infrastructure.Services;

/// <summary>
/// SMS delivery service stub.
/// Full Twilio / MSG91 implementation in Phase 11 (Notifications).
/// </summary>
public sealed class SmsService(ILogger<SmsService> logger) : ISmsService
{
    public async Task SendAsync(string to, string message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("SMS (stub): To={To} — configure provider in Phase 11.", to);
        await Task.CompletedTask;
    }
}
