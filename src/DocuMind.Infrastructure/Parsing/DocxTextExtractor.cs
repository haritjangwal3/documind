using DocuMind.Application.Common.Interfaces;
using DocumentFormat.OpenXml.Wordprocessing;
using DocumentFormat.OpenXml.Packaging;

namespace DocuMind.Infrastructure.Parsing;

/// <summary>Extracts paragraph text from .docx files using Microsoft's OpenXml SDK.</summary>
public class DocxTextExtractor : IDocumentTextExtractor
{
    public bool CanHandle(string fileExtension) => fileExtension == ".docx";

    public Task<string> ExtractTextAsync(Stream content, CancellationToken cancellationToken)
    {
        // The OpenXml SDK is synchronous; there's no true async I/O to await here.
        using var wordDocument = WordprocessingDocument.Open(content, isEditable: false);
        var body = wordDocument.MainDocumentPart?.Document?.Body;

        var paragraphs = body?
            .Elements<Paragraph>()
            .Select(p => p.InnerText)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            ?? [];

        return Task.FromResult(string.Join("\n\n", paragraphs));
    }
}
