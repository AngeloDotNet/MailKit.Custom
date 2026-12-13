namespace MailKit.Custom.Models
{
    /// <summary>An email to send. At least one recipient among To, Cc and Bcc is required.</summary>
    public sealed record EmailMessage
    {
        /// <summary>Sender. When null, <see cref="Options.SmtpOptions.DefaultFrom"/> is used.</summary>
        public EmailAddress? From { get; init; }

        /// <summary>Primary recipients.</summary>
        public IReadOnlyList<EmailAddress> To { get; init; } = [];

        /// <summary>Carbon copy recipients.</summary>
        public IReadOnlyList<EmailAddress> Cc { get; init; } = [];

        /// <summary>Blind carbon copy recipients.</summary>
        public IReadOnlyList<EmailAddress> Bcc { get; init; } = [];

        /// <summary>Addresses that receive the replies.</summary>
        public IReadOnlyList<EmailAddress> ReplyTo { get; init; } = [];

        /// <summary>Subject line.</summary>
        public required string Subject { get; init; }

        /// <summary>Message body, plain text or HTML according to <see cref="IsHtml"/>.</summary>
        public required string Body { get; init; }

        /// <summary>True if <see cref="Body"/> is HTML.</summary>
        public bool IsHtml { get; init; }

        /// <summary>Attached files.</summary>
        public IReadOnlyList<EmailAttachment> Attachments { get; init; } = [];
    }
}

