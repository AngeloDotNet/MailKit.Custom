using MailKit.Custom.Models;
using MailKit.Custom.Options;
using MailKit.Custom.Services.Interfaces;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace MailKit.Custom.Services
{
    /// <summary><see cref="IEmailSender"/> implementation based on MailKit.</summary>
    /// <param name="clientFactory">Creates the SMTP client used for each message.</param>
    /// <param name="options">SMTP server settings.</param>
    /// <param name="logger">Logger.</param>
    public sealed partial class MailKitEmailSender(
        ISmtpClientFactory clientFactory,
        IOptions<SmtpOptions> options,
        ILogger<MailKitEmailSender> logger) : IEmailSender
    {
        /// <inheritdoc />
        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(message);

            var settings = options.Value;

            // Built before connecting, so that an invalid message never reaches the server.
            using var mimeMessage = CreateMimeMessage(message, settings.DefaultFrom);
            using var client = clientFactory.Create();
            client.Timeout = (int)settings.Timeout.TotalMilliseconds;

            await client.ConnectAsync(settings.Host, settings.Port, settings.Security, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrEmpty(settings.Username))
            {
                await client.AuthenticateAsync(settings.Username, settings.Password ?? string.Empty, cancellationToken).ConfigureAwait(false);
            }

            await client.SendAsync(mimeMessage, cancellationToken).ConfigureAwait(false);
            LogSent(mimeMessage.MessageId);

            await DisconnectAsync(client).ConfigureAwait(false);
        }

        // The message has already been accepted: an error here must not make the caller send it again.
        private async Task DisconnectAsync(ISmtpClient client)
        {
            try
            {
                await client.DisconnectAsync(true, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                LogDisconnectFailed(ex);
            }
        }

        private static MimeMessage CreateMimeMessage(EmailMessage message, EmailAddress? defaultFrom)
        {
            var from = message.From ?? defaultFrom
                ?? throw new ArgumentException("No sender: set From or SmtpOptions.DefaultFrom.", nameof(message));

            if (message.To.Count + message.Cc.Count + message.Bcc.Count == 0)
            {
                throw new ArgumentException("At least one recipient is required.", nameof(message));
            }

            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(ToMailbox(from));
            mimeMessage.To.AddRange(message.To.Select(ToMailbox));
            mimeMessage.Cc.AddRange(message.Cc.Select(ToMailbox));
            mimeMessage.Bcc.AddRange(message.Bcc.Select(ToMailbox));
            mimeMessage.ReplyTo.AddRange(message.ReplyTo.Select(ToMailbox));
            mimeMessage.Subject = message.Subject;
            mimeMessage.Body = CreateBody(message);

            return mimeMessage;
        }

        private static MailboxAddress ToMailbox(EmailAddress address)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(address.Address);

            return new MailboxAddress(address.Name, address.Address);
        }

        private static MimeEntity CreateBody(EmailMessage message)
        {
            var builder = new BodyBuilder();

            if (message.IsHtml)
            {
                builder.HtmlBody = message.Body;
            }
            else
            {
                builder.TextBody = message.Body;
            }

            foreach (var attachment in message.Attachments)
            {
                if (!ContentType.TryParse(attachment.ContentType ?? string.Empty, out var contentType))
                {
                    contentType = new ContentType("application", "octet-stream");
                }

                builder.Attachments.Add(attachment.FileName, attachment.Content.ToArray(), contentType);
            }

            return builder.ToMessageBody();
        }

        [LoggerMessage(Level = LogLevel.Information, Message = "Email {MessageId} sent.")]
        private partial void LogSent(string? messageId);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Email sent, but disconnecting from the SMTP server failed.")]
        private partial void LogDisconnectFailed(Exception exception);
    }
}

