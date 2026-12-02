using Hivify.AI;
using Hivify.AI.Agents;
using Hivify.AI.Services.FeedGenerator;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OllamaSharp;




public static class AICollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddHivifyAIServices(IConfiguration configuration)
        {
            services.Configure<AiOptions>(configuration.GetSection("Ai"));

            services.AddSingleton<IChatClient>(sp =>
            {
                var options = sp.GetRequiredService<IOptions<AiOptions>>().Value;
                return new OllamaApiClient(
                    new Uri(options.OllamaEndpoint),
                    options.OllamaModel);
            });
            services.AddScoped<IHivifyAgent, HivifyAgent>();

            services.AddScoped<IFeedGenerator, FeedGenerator>();


            return services;
        }
    }
}
