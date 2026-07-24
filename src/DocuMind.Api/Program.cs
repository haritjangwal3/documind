using DocuMind.Api.Endpoints;
using DocuMind.Api.Middleware;
using DocuMind.Application;
using DocuMind.Infrastructure;
using DocuMind.Infrastructure.Persistence;
using DocuMind.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "DocuMind API", Version = "v1" });
});

var app = builder.Build();

// Apply pending migrations and seed the default workspace + sample document on startup. Fine for
// a portfolio/demo skeleton; a production system would run migrations as a separate release step.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    // The InMemory provider (used by integration tests) doesn't support migrations.
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }

    await DbSeeder.SeedAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseCors("Frontend");

app.MapGet("/health", () => Results.Ok(new { status = "healthy" })).WithTags("Health");

app.MapWorkspaceEndpoints();
app.MapDocumentEndpoints();
app.MapChatEndpoints();

app.Run();

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program;
