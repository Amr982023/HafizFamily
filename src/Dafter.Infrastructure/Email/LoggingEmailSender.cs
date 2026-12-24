using Dafter.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Dafter.Infrastructure.Email;

/// <summary>
/// Stand-in until a sender is chosen. It logs the message instead of sending it, so no
/// email leaves the machine and no credentials are needed to run the app locally.
/// Swapping in SMTP or an API sender is a single registration.
/// </summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("EMAIL to {To} | {Subject} | {Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
