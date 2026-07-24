using DocuMind.Domain.Common;

namespace DocuMind.Domain.Entities;

/// <summary>A retrievable slice of a document's text, with its embedding vector for similarity search.</summary>
public class Chunk : BaseEntity
{
    private Chunk() { } // EF Core

    public Chunk(Guid documentId, int chunkIndex, string content, float[] embedding)
    {
        DocumentId = documentId;
        ChunkIndex = chunkIndex;
        Content = content;
        Embedding = embedding;
    }

    public Guid DocumentId { get; private set; }
    public Document Document { get; private set; } = null!;
    public int ChunkIndex { get; private set; }
    public string Content { get; private set; } = null!;
    public float[] Embedding { get; private set; } = [];
}
