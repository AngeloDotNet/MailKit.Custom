using MailKit.Net.Smtp;

namespace MailKit.Custom.Services.Interfaces;

/// <summary>Creates SMTP clients. Replace it to customize the client, for example in tests.</summary>
public interface ISmtpClientFactory
{
    /// <summary>Creates a new, not connected client. The caller disposes it.</summary>
    ISmtpClient Create();
}