namespace DocuMind.Application.Common.Interfaces;

/// <summary>
/// Turns text into a vector for similarity search. Async by design even though the current
/// (hashing-based) implementation is pure CPU work - a real embedding provider (Voyage AI,
/// OpenAI, etc.) would make an HTTP call here, and callers shouldn't need to change.
/// </summary>
public interface IEmbeddingService
{
    Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken);
}
