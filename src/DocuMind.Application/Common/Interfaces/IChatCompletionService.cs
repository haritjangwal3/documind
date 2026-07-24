namespace DocuMind.Application.Common.Interfaces;

/// <summary>One retrieved chunk, numbered so the model can cite it by number instead of inventing an ID.</summary>
public sealed record RetrievedChunkContext(int SourceNumber, string DocumentName, string Content);

/// <summary>The model's answer plus which numbered sources it actually drew on.</summary>
public sealed record ChatCompletionResult(string Answer, IReadOnlyList<int> CitedSourceNumbers);

/// <summary>
/// Synthesizes a grounded answer from retrieved context. Application depends only on this
/// contract; Infrastructure's implementation calls Claude via the Anthropic SDK, so swapping
/// providers later never touches a command/query handler.
/// </summary>
public interface IChatCompletionService
{
    Task<ChatCompletionResult> AskAsync(
        string question, IReadOnlyList<RetrievedChunkContext> context, CancellationToken cancellationToken);
}
