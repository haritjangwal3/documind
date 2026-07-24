using DocuMind.Application.Common.Interfaces;

namespace DocuMind.Api.Tests;

/// <summary>
/// Swapped in for the real Anthropic-backed service in tests, so the integration suite can
/// verify retrieval, citation mapping, and the HTTP pipeline without a live ANTHROPIC_API_KEY or
/// network access. Deterministically "cites" every source it was given.
/// </summary>
public class FakeChatCompletionService : IChatCompletionService
{
    public Task<ChatCompletionResult> AskAsync(
        string question, IReadOnlyList<RetrievedChunkContext> context, CancellationToken cancellationToken)
    {
        var answer = $"Fake answer to '{question}' using {context.Count} source(s).";
        var citedSourceNumbers = context.Select(c => c.SourceNumber).ToList();
        return Task.FromResult(new ChatCompletionResult(answer, citedSourceNumbers));
    }
}
