namespace DocuMind.Application.Common.Interfaces;

/// <summary>
/// Extracts plain text from one uploaded file format. Multiple implementations are registered in
/// Infrastructure (.txt/.md, .docx, ...); the ingestion pipeline picks the first one whose
/// <see cref="CanHandle"/> matches the file's extension. Dispatching on the file extension rather
/// than the client-supplied Content-Type header is deliberate - browsers/clients frequently send
/// a generic "application/octet-stream" for extensions they don't recognize, which would make
/// Content-Type-based dispatch ambiguous between formats.
/// </summary>
public interface IDocumentTextExtractor
{
    /// <param name="fileExtension">Lowercase, including the leading dot (e.g. ".txt").</param>
    bool CanHandle(string fileExtension);

    Task<string> ExtractTextAsync(Stream content, CancellationToken cancellationToken);
}
