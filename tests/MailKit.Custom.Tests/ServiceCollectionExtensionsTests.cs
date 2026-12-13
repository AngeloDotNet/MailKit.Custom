using MailKit.Custom.DependencyInjection;
using MailKit.Custom.Options;
using MailKit.Custom.Services;
using MailKit.Custom.Services.Interfaces;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace MailKit.Custom.Tests;

public class ServiceCollectionExtensionsTests
{
    private static ServiceProvider Build(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMailKitEmailSender(configuration.GetSection("Smtp"));

        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddMailKitEmailSender_BindsConfigurationAndResolvesSender()
    {
        using var provider = Build(new()
        {
            ["Smtp:Host"] = "smtp.example.com",
            ["Smtp:Port"] = "465",
            ["Smtp:Security"] = "SslOnConnect",
            ["Smtp:Timeout"] = "00:00:30",
            ["Smtp:DefaultFrom:Address"] = "from@example.com",
            ["Smtp:DefaultFrom:Name"] = "App"
        });

        var options = provider.GetRequiredService<IOptions<SmtpOptions>>().Value;

        Assert.Equal(465, options.Port);
        Assert.Equal(SecureSocketOptions.SslOnConnect, options.Security);
        Assert.Equal(TimeSpan.FromSeconds(30), options.Timeout);
        Assert.Equal("from@example.com", options.DefaultFrom?.Address);
        Assert.IsType<MailKitEmailSender>(provider.GetRequiredService<IEmailSender>());
    }

    [Theory]
    [InlineData("Smtp:Host", "")]
    [InlineData("Smtp:Port", "0")]
    [InlineData("Smtp:Timeout", "00:00:00")]
    [InlineData("Smtp:Username", "user")]
    [InlineData("Smtp:DefaultFrom:Name", "App")]
    public void AddMailKitEmailSender_InvalidOptions_Throws(string key, string value)
    {
        var values = new Dictionary<string, string?> { ["Smtp:Host"] = "smtp.example.com", [key] = value };
        using var provider = Build(values);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<SmtpOptions>>().Value);
    }

    [Fact]
    public void AddMailKitEmailSender_WithDelegate_ConfiguresOptions()
    {
        var services = new ServiceCollection();
        services.AddMailKitEmailSender(o => o.Host = "smtp.example.com");
        using var provider = services.BuildServiceProvider();

        Assert.Equal("smtp.example.com", provider.GetRequiredService<IOptions<SmtpOptions>>().Value.Host);
    }
}
