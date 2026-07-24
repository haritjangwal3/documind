using DocuMind.Application.Common.Interfaces;

namespace DocuMind.Infrastructure.Parsing;

/// <summary>Handles .txt and .md uploads - both are just UTF-8 text, no real parsing needed.</summary>
public class PlainTextExtractor : IDocumentTextExtractor
{
    public bool CanHandle(string fileExtension) => fileExtension is ".txt" or ".md";

    public async Task<string> ExtractTextAsync(Stream content, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(content);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
