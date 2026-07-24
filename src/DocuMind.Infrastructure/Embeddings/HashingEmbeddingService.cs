using DocuMind.Application.Common.Interfaces;
using DocuMind.Domain.Services;

namespace DocuMind.Infrastructure.Embeddings;

/// <summary>
/// Wraps the dependency-free hashing-trick embedder from Domain. See TextEmbedder for why this
/// stands in for a real embedding API in this build.
/// </summary>
public class HashingEmbeddingService : IEmbeddingService
{
    public Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken) =>
        Task.FromResult(TextEmbedder.Embed(text));
}
