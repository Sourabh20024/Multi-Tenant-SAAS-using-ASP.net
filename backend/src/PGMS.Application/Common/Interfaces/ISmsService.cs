namespace PGMS.Application.Common.Interfaces;

/// <summary>Abstraction over SMS delivery (Twilio / MSG91).</summary>
public interface ISmsService
{
    Task SendAsync(string to, string message, CancellationToken cancellationToken = default);
}
