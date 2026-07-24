using DocuMind.Application.Common.Interfaces;
using DocuMind.Domain.Entities;
using DocuMind.Domain.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DocuMind.Infrastructure.Ingestion;

/// <summary>
/// Drains the ingestion queue and runs each document through parse -> chunk -> embed -> ready,
/// updating <see cref="Document"/>'s status as it goes so the frontend can poll and show
/// progress. One document failing doesn't stop the worker from processing the rest.
/// </summary>
public class IngestionBackgroundService(
    IIngestionQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<IngestionBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var documentId in queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await ProcessDocumentAsync(documentId, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Ingestion failed for document {DocumentId}", documentId);
                    await MarkFailedAsync(documentId, ex.Message, stoppingToken);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown - nothing to do.
        }
    }

    private async Task ProcessDocumentAsync(Guid documentId, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var extractors = scope.ServiceProvider.GetRequiredService<IEnumerable<IDocumentTextExtractor>>();
        var embeddingService = scope.ServiceProvider.GetRequiredService<IEmbeddingService>();

        var document = await db.Documents.FindAsync([documentId], cancellationToken);
        if (document is null)
        {
            logger.LogWarning("Ingestion worker picked up unknown document {DocumentId}", documentId);
            return;
        }

        document.MarkParsing();
        await db.SaveChangesAsync(cancellationToken);

        var extension = Path.GetExtension(document.FileName).ToLowerInvariant();
        var extractor = extractors.FirstOrDefault(e => e.CanHandle(extension))
            ?? throw new InvalidOperationException($"No text extractor registered for '{extension}' files.");

        string text;
        using (var stream = new MemoryStream(document.RawContent))
        {
            text = await extractor.ExtractTextAsync(stream, cancellationToken);
        }

        var chunkTexts = TextChunker.Chunk(text);
        if (chunkTexts.Count == 0)
        {
            throw new InvalidOperationException("No extractable text was found in this document.");
        }

        document.MarkEmbedding();
        await db.SaveChangesAsync(cancellationToken);

        for (var i = 0; i < chunkTexts.Count; i++)
        {
            var embedding = await embeddingService.EmbedAsync(chunkTexts[i], cancellationToken);
            db.Chunks.Add(new Chunk(document.Id, i, chunkTexts[i], embedding));
        }

        document.MarkReady();
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Ingested document {DocumentId} into {ChunkCount} chunks", documentId, chunkTexts.Count);
    }

    private async Task MarkFailedAsync(Guid documentId, string errorMessage, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var document = await db.Documents.FindAsync([documentId], cancellationToken);
        if (document is null)
        {
            return;
        }

        document.MarkFailed(errorMessage);
        await db.SaveChangesAsync(cancellationToken);
    }
}
