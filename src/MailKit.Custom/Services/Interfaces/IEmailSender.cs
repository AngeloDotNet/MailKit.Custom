using MailKit.Custom.Models;

namespace MailKit.Custom.Services.Interfaces;

/// <summary>Sends email messages.</summary>
public interface IEmailSender
{
    /// <summary>Sends a message through the configured SMTP server.</summary>
    /// <param name="message">The message to send.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <exception cref="ArgumentException">The message has no sender, no recipient or an empty address.</exception>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

