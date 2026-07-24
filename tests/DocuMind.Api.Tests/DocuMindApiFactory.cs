using DocuMind.Application.Common.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DocuMind.Api.Tests;

/// <summary>
/// Boots the real Program.cs pipeline but (a) flips "Testing:UseInMemoryDatabase" so
/// DocuMind.Infrastructure's DependencyInjection registers EF Core's InMemory provider instead of
/// Npgsql, and (b) swaps the real Anthropic-backed IChatCompletionService for a fake one - neither
/// Postgres/Docker nor a live ANTHROPIC_API_KEY are available in CI/this sandbox, and the rest of
/// the pipeline (upload, ingestion, retrieval, citation mapping) is fully testable without either.
/// </summary>
public class DocuMindApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Testing:UseInMemoryDatabase"] = "true",
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IChatCompletionService>();
            services.AddScoped<IChatCompletionService, FakeChatCompletionService>();
        });
    }
}
