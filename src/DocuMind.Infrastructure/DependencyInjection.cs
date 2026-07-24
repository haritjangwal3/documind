using Anthropic;
using DocuMind.Application.Common.Interfaces;
using DocuMind.Infrastructure.Chat;
using DocuMind.Infrastructure.Common;
using DocuMind.Infrastructure.Embeddings;
using DocuMind.Infrastructure.Ingestion;
using DocuMind.Infrastructure.Parsing;
using DocuMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DocuMind.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Tests flip "Testing:UseInMemoryDatabase" so the full request pipeline can run without a
        // real Postgres instance/Docker - read lazily inside the options callback (evaluated at
        // first DbContext resolution, i.e. after all host configuration - including test overrides
        // - has been applied), not captured eagerly here.
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            if (configuration.GetValue<bool>("Testing:UseInMemoryDatabase"))
            {
                options.UseInMemoryDatabase("DocuMindTests");
            }
            else
            {
                options.UseNpgsql(configuration.GetConnectionString("Default"));
            }
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        services.AddScoped<IDocumentTextExtractor, PlainTextExtractor>();
        services.AddScoped<IDocumentTextExtractor, DocxTextExtractor>();

        services.AddScoped<IEmbeddingService, HashingEmbeddingService>();

        // The Anthropic SDK client reads ANTHROPIC_API_KEY from the environment automatically.
        services.AddSingleton(new AnthropicClient());
        services.AddScoped<IChatCompletionService, AnthropicChatCompletionService>();

        services.AddSingleton<IIngestionQueue, ChannelIngestionQueue>();
        services.AddHostedService<IngestionBackgroundService>();

        return services;
    }
}
