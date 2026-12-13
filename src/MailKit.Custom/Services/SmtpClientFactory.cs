using MailKit.Net.Smtp;
using MailKit.Custom.Services.Interfaces;

namespace MailKit.Custom.Services
{
    internal sealed class SmtpClientFactory : ISmtpClientFactory
    {
        public ISmtpClient Create() => new SmtpClient();
    }
}

