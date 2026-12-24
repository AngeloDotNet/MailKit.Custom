<p align="center">
  <img src="https://raw.githubusercontent.com/AngeloDotNet/MailKit.Custom/master/Toolkit.png" alt="MailKit Custom" width="128" height="128">
</p>

# MailKit Custom

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License](https://img.shields.io/github/license/AngeloDotNet/MailKit.Custom)](https://github.com/AngeloDotNet/MailKit.Custom/blob/master/LICENSE)

A small .NET 10 library to send email with [MailKit](https://github.com/jstedfast/MailKit), configured through the Options pattern and dependency injection.

## Features

- Registration with one call, from configuration or from code
- Settings validated at startup
- Plain text or HTML messages, with `Cc`, `Bcc`, `ReplyTo` and attachments
- Default sender for messages without `From`
- Original MailKit exceptions, with no automatic retries


## Installation

The library is available on [Personal NuGet](http://nuget.aepserver.it/packages/mailkit.custom).

```
dotnet nuget add source http://nuget.aepserver.it/v3/index.json --name aepserver --allow-insecure-connections
dotnet add package MailKit.Custom
```


## Configuration

*appsettings.json*
```json
{
  "Smtp": {
    "Host": "smtp.example.com",
    "Port": 587,
    "Security": "StartTls",
    "Username": "user@example.com",
    "Timeout": "00:01:00",
    "DefaultFrom": {
      "Address": "no-reply@example.com",
      "Name": "My application"
    }
  }
}
```

Do not store the password in `appsettings.json`: use user secrets, environment variables (`Smtp__Password`) or a secret store.

```
dotnet user-secrets set "Smtp:Password" "<password>"
```

| Setting | Default | Notes |
|---|---|---|
| `Host` | | Required |
| `Port` | `587` | |
| `Security` | `Auto` | `None`, `Auto`, `SslOnConnect`, `StartTls`, `StartTlsWhenAvailable` |
| `Username`, `Password` | | Leave empty if the server does not require authentication |
| `Timeout` | `00:02:00` | From 1 second to 10 minutes |
| `DefaultFrom` | | Used when a message has no `From` |

Invalid settings stop the application at startup.


## Usage

*Program.cs*
```csharp
using MailKit.Custom.DependencyInjection;
using MailKit.Custom.Models;
using MailKit.Custom.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMailKitEmailSender(builder.Configuration.GetSection("Smtp"));

var app = builder.Build();

app.MapPost("/welcome", async (IEmailSender emailSender, CancellationToken cancellationToken) =>
{
    var message = new EmailMessage
    {
        To = [new EmailAddress { Address = "mario.rossi@example.com", Name = "Mario Rossi" }],
        Subject = "Welcome",
        Body = "<h1>Welcome!</h1>",
        IsHtml = true
    };

    await emailSender.SendAsync(message, cancellationToken);

    return Results.Ok();
});

app.Run();
```

`EmailMessage` also has `From`, `Cc`, `Bcc`, `ReplyTo` and `Attachments`. At least one recipient among `To`, `Cc` and `Bcc` is required.

Errors from the SMTP server are thrown as the original MailKit exceptions. The library does not retry, to avoid sending the same email twice.

Decide on the server who can receive an email and what it contains: an endpoint that sends whatever the client asks for can be used to send spam.

### Attachments from an uploaded file

```csharp
static async Task<EmailAttachment> ToAttachmentAsync(IFormFile file, CancellationToken cancellationToken)
{
    using var stream = new MemoryStream();
    await file.CopyToAsync(stream, cancellationToken);

    return new EmailAttachment
    {
        FileName = file.FileName,
        Content = stream.ToArray(),
        ContentType = file.ContentType
    };
}
```


## Migrating from 1.x to 2.0

Version 2.0 requires .NET 10 and is not compatible with 1.x.

| 1.x | 2.0 |
|---|---|
| `IEmailSenderService.SendEmailAsync(InputMailSender)` | `IEmailSender.SendAsync(EmailMessage, CancellationToken)` |
| `services.AddTransient<IEmailSenderService, MailKitEmailSender>()` | `services.AddMailKitEmailSender(...)` |
| `mailOptions` in every message | `SmtpOptions` from configuration |
| `Mittente`, or `MittenteNominativo` and `MittenteEmail` | `From` |
| `Destinatario`, or `DestinatarioNominativo` and `DestinatarioEmail` | `To` |
| `Oggetto`, `Messaggio`, `FormatoHtml` | `Subject`, `Body`, `IsHtml` |
| `Allegato`, `Allegati` (`IFormFile`) | `Attachments` (`EmailAttachment`) |
| `Exception` for every error | Original exceptions |
