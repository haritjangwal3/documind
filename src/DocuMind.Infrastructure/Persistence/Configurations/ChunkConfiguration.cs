using DocuMind.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocuMind.Infrastructure.Persistence.Configurations;

public class ChunkConfiguration : IEntityTypeConfiguration<Chunk>
{
    public void Configure(EntityTypeBuilder<Chunk> builder)
    {
        builder.ToTable("Chunks");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Content).IsRequired();

        // Npgsql maps float[] to a native Postgres "real[]" array column; EF Core's InMemory
        // provider stores it as a plain CLR array. Similarity ranking itself (VectorSimilarity)
        // happens in application code either way - see its XML doc for why.
        builder.Property(c => c.Embedding).IsRequired();

        builder.HasIndex(c => c.DocumentId);
    }
}
