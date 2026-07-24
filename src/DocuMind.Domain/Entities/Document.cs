using DocuMind.Domain.Common;
using DocuMind.Domain.Enums;

namespace DocuMind.Domain.Entities;

/// <summary>An uploaded file being ingested (parsed, chunked, embedded) for retrieval.</summary>
public class Document : BaseEntity
{
    private Document() { } // EF Core

    public Document(Guid workspaceId, string fileName, string contentType, byte[] rawContent)
    {
        WorkspaceId = workspaceId;
        FileName = fileName;
        ContentType = contentType;
        RawContent = rawContent;
        Status = DocumentStatus.Queued;
        UploadedUtc = DateTime.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;

    /// <summary>
    /// The original uploaded bytes, kept so the background ingestion worker (which runs outside
    /// the HTTP request that received the upload) can parse them. Stored in the database rather
    /// than a blob store/filesystem to avoid another moving part for this portfolio build.
    /// </summary>
    public byte[] RawContent { get; private set; } = [];

    public DocumentStatus Status { get; private set; }
    public DateTime UploadedUtc { get; private set; }
    public string? ErrorMessage { get; private set; }

    public ICollection<Chunk> Chunks { get; private set; } = new List<Chunk>();

    public void MarkParsing() => Status = DocumentStatus.Parsing;

    public void MarkEmbedding() => Status = DocumentStatus.Embedding;

    public void MarkReady() => Status = DocumentStatus.Ready;

    public void MarkFailed(string errorMessage)
    {
        Status = DocumentStatus.Failed;
        ErrorMessage = errorMessage;
    }
}
