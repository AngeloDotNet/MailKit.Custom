using System.ComponentModel.DataAnnotations;
using MailKit.Custom.Models;
using MailKit.Security;

namespace MailKit.Custom.Options
{
    /// <summary>SMTP server settings, usually bound from application configuration.</summary>
    public sealed class SmtpOptions
    {
        /// <summary>SMTP server host name.</summary>
        [Required]
        public string Host { get; set; } = string.Empty;

        /// <summary>SMTP server port.</summary>
        [Range(1, 65535)]
        public int Port { get; set; } = 587;

        /// <summary>Connection security mode.</summary>
        public SecureSocketOptions Security { get; set; } = SecureSocketOptions.Auto;

        /// <summary>User name. Leave empty if the server does not require authentication.</summary>
        public string? Username { get; set; }

        /// <summary>Password, required when <see cref="Username"/> is set. Keep it in a secret store.</summary>
        public string? Password { get; set; }

        /// <summary>Timeout of each network operation.</summary>
        [Range(typeof(TimeSpan), "00:00:01", "00:10:00", ParseLimitsInInvariantCulture = true)]
        public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(2);

        /// <summary>Sender used when a message does not specify one.</summary>
        public EmailAddress? DefaultFrom { get; set; }
    }
}

