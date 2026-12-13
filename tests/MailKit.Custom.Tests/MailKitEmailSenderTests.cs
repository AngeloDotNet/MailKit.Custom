using MailKit.Custom.Models;
using MailKit.Custom.Options;
using MailKit.Custom.Services;
using MailKit.Custom.Services.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging.Abstractions;
using MimeKit;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace MailKit.Custom.Tests;

public class MailKitEmailSenderTests
{
    private readonly ISmtpClient client = Substitute.For<ISmtpClient>();
    private readonly SmtpOptions options = new() { Host = "smtp.example.com" };
    private MimeMessage? sent;
    private byte[]? sentBytes;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public MailKitEmailSenderTests()
    {
        client.When(c => c.SendAsync(Arg.Any<ISendRequest>(), Arg.Any<CancellationToken>()))
            .Do(call =>
            {
                // The message is disposed after the send, so it is captured here.
                sent = call.Arg<ISendRequest>().Message;
                using var stream = new MemoryStream();
                sent.WriteTo(stream, CancellationToken.None);
                sentBytes = stream.ToArray();
            });
    }

    private MailKitEmailSender CreateSender()
    {
        var factory = Substitute.For<ISmtpClientFactory>();
        factory.Create().Returns(client);

        return new MailKitEmailSender(factory, Microsoft.Extensions.Options.Options.Create(options), NullLogger<MailKitEmailSender>.Instance);
    }

    private static EmailAddress Address(string address, string? name = null) => new() { Address = address, Name = name };

    private static EmailMessage Message() => new()
    {
        From = Address("from@example.com"),
        To = [Address("to@example.com")],
        Subject = "Subject",
        Body = "Body"
    };

    private MimeMessage SentCopy()
    {
        Assert.NotNull(sentBytes);
        using var stream = new MemoryStream(sentBytes);

        return MimeMessage.Load(stream, Token);
    }

    [Fact]
    public async Task SendAsync_ConnectsSendsAndDisposes()
    {
        await CreateSender().SendAsync(Message(), Token);

        await client.Received(1).ConnectAsync("smtp.example.com", 587, SecureSocketOptions.Auto, Token);
        Assert.NotNull(sent);
        await client.Received(1).DisconnectAsync(true, CancellationToken.None);
        client.Received(1).Dispose();
        Assert.Equal(120_000, client.Timeout);
    }

    [Fact]
    public async Task SendAsync_WithoutUsername_DoesNotAuthenticate()
    {
        await CreateSender().SendAsync(Message(), Token);

        await client.DidNotReceiveWithAnyArgs().AuthenticateAsync(default(string)!, default!, Token);
    }

    [Fact]
    public async Task SendAsync_WithUsername_Authenticates()
    {
        options.Username = "user";
        options.Password = "secret";

        await CreateSender().SendAsync(Message(), Token);

        await client.Received(1).AuthenticateAsync("user", "secret", Token);
    }

    [Fact]
    public async Task SendAsync_FillsEveryRecipientList()
    {
        var message = Message() with
        {
            To = [Address("a@example.com"), Address("b@example.com")],
            Cc = [Address("c@example.com")],
            Bcc = [Address("d@example.com")],
            ReplyTo = [Address("e@example.com")]
        };

        await CreateSender().SendAsync(message, Token);

        Assert.NotNull(sentBytes);
        var copy = SentCopy();
        Assert.Equal(["a@example.com", "b@example.com"], copy.To.Mailboxes.Select(m => m.Address));
        Assert.Equal("c@example.com", Assert.Single(copy.Cc.Mailboxes).Address);
        Assert.Equal("e@example.com", Assert.Single(copy.ReplyTo.Mailboxes).Address);
    }

    [Fact]
    public async Task SendAsync_OnlyBcc_IsAccepted()
    {
        await CreateSender().SendAsync(Message() with { To = [], Bcc = [Address("d@example.com")] }, Token);

        Assert.NotNull(sent);
    }

    [Theory]
    [InlineData("Rossi, Mario")]
    [InlineData("Mario <Admin>")]
    public async Task SendAsync_KeepsSpecialCharactersInNames(string name)
    {
        await CreateSender().SendAsync(Message() with { To = [Address("to@example.com", name)] }, Token);

        var recipient = Assert.Single(SentCopy().To.Mailboxes);
        Assert.Equal(name, recipient.Name);
        Assert.Equal("to@example.com", recipient.Address);
    }

    [Fact]
    public async Task SendAsync_WithoutFrom_UsesDefaultFrom()
    {
        options.DefaultFrom = Address("default@example.com");

        await CreateSender().SendAsync(Message() with { From = null }, Token);

        Assert.Equal("default@example.com", Assert.Single(SentCopy().From.Mailboxes).Address);
    }

    [Fact]
    public async Task SendAsync_WithoutAnySender_ThrowsBeforeConnecting()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CreateSender().SendAsync(Message() with { From = null }, Token));

        await client.DidNotReceiveWithAnyArgs().ConnectAsync(default!, default, default(SecureSocketOptions), Token);
    }

    [Fact]
    public async Task SendAsync_WithoutRecipients_Throws() =>
        await Assert.ThrowsAsync<ArgumentException>(() => CreateSender().SendAsync(Message() with { To = [] }, Token));

    [Fact]
    public async Task SendAsync_EmptyAddress_Throws() =>
        await Assert.ThrowsAsync<ArgumentException>(() => CreateSender().SendAsync(Message() with { To = [Address(" ")] }, Token));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendAsync_SetsTextOrHtmlBody(bool isHtml)
    {
        await CreateSender().SendAsync(Message() with { IsHtml = isHtml }, Token);

        var copy = SentCopy();
        Assert.Equal("Body", (isHtml ? copy.HtmlBody : copy.TextBody)?.TrimEnd());
        Assert.Null(isHtml ? copy.TextBody : copy.HtmlBody);
    }

    [Theory]
    [InlineData("application/pdf", "application/pdf")]
    [InlineData(null, "application/octet-stream")]
    [InlineData("not valid", "application/octet-stream")]
    public async Task SendAsync_AddsAttachments(string? contentType, string expected)
    {
        var message = Message() with
        {
            Attachments = [new EmailAttachment { FileName = "file.pdf", Content = new byte[] { 1, 2, 3 }, ContentType = contentType }]
        };

        await CreateSender().SendAsync(message, Token);

        var part = Assert.IsType<MimePart>(Assert.Single(SentCopy().Attachments));
        Assert.Equal("file.pdf", part.FileName);
        Assert.Equal(expected, part.ContentType.MimeType);
        Assert.NotNull(part.Content);
        using var content = new MemoryStream();
        part.Content.DecodeTo(content, Token);
        Assert.Equal(new byte[] { 1, 2, 3 }, content.ToArray());
    }

    [Fact]
    public async Task SendAsync_ServerError_IsNotWrapped()
    {
        client.ConnectAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<SecureSocketOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new SmtpProtocolException("down"));

        await Assert.ThrowsAsync<SmtpProtocolException>(() => CreateSender().SendAsync(Message(), Token));
        client.Received(1).Dispose();
    }

    [Fact]
    public async Task SendAsync_Cancelled_Propagates()
    {
        client.ConnectAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<SecureSocketOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() => CreateSender().SendAsync(Message(), Token));
    }

    [Fact]
    public async Task SendAsync_DisconnectFailureAfterSend_DoesNotThrow()
    {
        client.DisconnectAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).ThrowsAsync(new IOException("reset"));

        await CreateSender().SendAsync(Message(), Token);

        Assert.NotNull(sent);
    }
}
