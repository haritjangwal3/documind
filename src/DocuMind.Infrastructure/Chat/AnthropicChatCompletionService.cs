using System.Text.Json;
using System.Text.Json.Serialization;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using DocuMind.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace DocuMind.Infrastructure.Chat;

/// <summary>
/// Synthesizes answers over retrieved document chunks using Claude via the official Anthropic
/// .NET SDK. Sources are numbered in the prompt and Claude is asked to report which numbers it
/// actually drew on (via structured output), rather than asked to invent quotes or IDs - the
/// caller maps those numbers back to the real chunk/document metadata it already has.
///
/// Fails soft: if the API call fails for any reason (most commonly: no ANTHROPIC_API_KEY
/// configured), this returns an explanatory answer instead of throwing, so the rest of the app
/// (upload, ingestion, retrieval) stays fully demoable without a key.
/// </summary>
public class AnthropicChatCompletionService(AnthropicClient client, ILogger<AnthropicChatCompletionService> logger)
    : IChatCompletionService
{
    private const string SystemPrompt =
        "You are DocuMind, a document Q&A assistant. Answer the user's question using ONLY the " +
        "numbered sources provided below - never use outside knowledge. If the sources don't " +
        "contain enough information to answer, say so plainly instead of guessing. Report exactly " +
        "which source numbers you actually relied on to produce the answer.";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task<ChatCompletionResult> AskAsync(
        string question, IReadOnlyList<RetrievedChunkContext> context, CancellationToken cancellationToken)
    {
        var userPrompt = BuildUserPrompt(question, context);

        try
        {
            var response = await client.Messages.Create(new MessageCreateParams
            {
                Model = Model.ClaudeOpus4_8,
                MaxTokens = 2048,
                Thinking = new ThinkingConfigAdaptive(),
                System = SystemPrompt,
                Messages = [new() { Role = Role.User, Content = userPrompt }],
                OutputConfig = new OutputConfig { Format = BuildAnswerSchema() },
            }, cancellationToken);

            if (response.StopReason == "refusal")
            {
                logger.LogWarning("Claude declined to answer (stop_reason=refusal)");
                return new ChatCompletionResult(
                    "The AI declined to answer this question. Try rephrasing it.", []);
            }

            foreach (var block in response.Content)
            {
                if (block.TryPickText(out TextBlock? text))
                {
                    var parsed = JsonSerializer.Deserialize<StructuredAnswer>(text.Text, JsonOptions);
                    if (parsed is not null)
                    {
                        return new ChatCompletionResult(parsed.Answer, parsed.CitedSourceNumbers);
                    }
                }
            }

            logger.LogWarning("Claude response contained no parseable text block");
            return new ChatCompletionResult("The AI returned an unexpected response format.", []);
        }
        catch (AnthropicApiException ex)
        {
            logger.LogError(ex, "Anthropic API call failed");
            return new ChatCompletionResult(
                "AI answer generation isn't available right now (the Anthropic API call failed - " +
                "check that ANTHROPIC_API_KEY is configured). The most relevant document excerpts " +
                "are shown below as citations even though no synthesized answer could be produced.",
                context.Select(c => c.SourceNumber).ToList());
        }
    }

    private static string BuildUserPrompt(string question, IReadOnlyList<RetrievedChunkContext> context)
    {
        var sources = string.Join(
            "\n\n",
            context.Select(c => $"[Source {c.SourceNumber}] (from \"{c.DocumentName}\"):\n{c.Content}"));

        return $"Question: {question}\n\nSources:\n{sources}";
    }

    private static JsonOutputFormat BuildAnswerSchema() => new()
    {
        Schema = new Dictionary<string, JsonElement>
        {
            ["type"] = JsonSerializer.SerializeToElement("object"),
            ["properties"] = JsonSerializer.SerializeToElement(new
            {
                answer = new { type = "string", description = "The answer to the user's question, grounded only in the provided sources." },
                citedSourceNumbers = new
                {
                    type = "array",
                    items = new { type = "integer" },
                    description = "The numbers (from [Source N]) actually used to produce the answer.",
                },
            }),
            ["required"] = JsonSerializer.SerializeToElement(new[] { "answer", "citedSourceNumbers" }),
            ["additionalProperties"] = JsonSerializer.SerializeToElement(false),
        },
    };

    private sealed record StructuredAnswer(
        [property: JsonPropertyName("answer")] string Answer,
        [property: JsonPropertyName("citedSourceNumbers")] List<int> CitedSourceNumbers);
}
