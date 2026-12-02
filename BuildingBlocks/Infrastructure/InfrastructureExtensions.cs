
using BuildingBlocks.ApplicationPorts.CQRSMessaging;
using BuildingBlocks.ApplicationPorts.EmailSender;
using BuildingBlocks.ApplicationPorts.Storage;
using BuildingBlocks.Infrastructure.CQRSMessaging;
using BuildingBlocks.Infrastructure.Configuration;
using BuildingBlocks.Infrastructure.EmailSender;
using BuildingBlocks.Infrastructure.Storage.CloudinaryStorage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Resend;

namespace BuildingBlocks.Infrastructure;

public static class InfrastructureExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddBuildingBlocks(IConfiguration configuration, bool isDevelopment)
        {




            // CQRS
            services.AddScoped<ICommandSender, CommandSender>();
            services.AddScoped<IQuerySender, QuerySender>();

            // Storage
            services.Configure<CloudinaryOptions>(configuration.GetSection("Cloudinary"));

            services.AddScoped<IFileStorage, CloudinaryFileStorage>();

            // Frontend configuration
            services.Configure<FrontendOptions>(configuration.GetSection("Frontend"));

            // Email - conditional Resend registration only for non-development environments
            if (!isDevelopment)
            {
                var resendApiKey = configuration["Resend:ApiKey"];
                if (string.IsNullOrEmpty(resendApiKey))
                {
                    throw new InvalidOperationException(
                        "Resend:ApiKey is required for production environments.");
                }

                services.AddResend(options =>
                {
                    options.ApiToken = resendApiKey;
                });

                services.Configure<ResendOptions>(configuration.GetSection("Resend"));
                services.AddScoped<IEmailSender, ResendEmailSender>();
            }
            else
            {
                // Development: use logging-only email sender, no Resend client needed
                services.AddScoped<IEmailSender, DevelopmentEmailSender>();
            }





            return services;
        }

    }
}
