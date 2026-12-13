using MailKit.Custom.Options;
using MailKit.Custom.Services;
using MailKit.Custom.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace MailKit.Custom.DependencyInjection
{
    /// <summary>Registration of the email sender.</summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>Registers <see cref="IEmailSender"/> with settings read from a configuration section.</summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configuration">Section that contains the <see cref="SmtpOptions"/> values.</param>
        public static IServiceCollection AddMailKitEmailSender(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.AddOptions<SmtpOptions>().Bind(configuration);

            return services.AddCore();
        }

        /// <summary>Registers <see cref="IEmailSender"/> with settings set in code.</summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configure">Sets the <see cref="SmtpOptions"/> values.</param>
        public static IServiceCollection AddMailKitEmailSender(this IServiceCollection services, Action<SmtpOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);

            services.AddOptions<SmtpOptions>().Configure(configure);

            return services.AddCore();
        }

        private static IServiceCollection AddCore(this IServiceCollection services)
        {
            services.AddOptions<SmtpOptions>()
                .ValidateDataAnnotations()
                .Validate(o => string.IsNullOrEmpty(o.Username) || !string.IsNullOrEmpty(o.Password), "Password is required when Username is set.")
                .Validate(o => o.DefaultFrom is null || !string.IsNullOrWhiteSpace(o.DefaultFrom.Address), "DefaultFrom.Address must not be empty.")
                .ValidateOnStart();

            services.TryAddSingleton<ISmtpClientFactory, SmtpClientFactory>();
            services.TryAddSingleton<IEmailSender, MailKitEmailSender>();

            return services;
        }
    }
}

