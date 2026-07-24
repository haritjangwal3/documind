using DocuMind.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocuMind.Application.Common.Interfaces;

/// <summary>
/// The Application layer's view of persistence. Infrastructure implements this on the real EF
/// Core DbContext - the Dependency Inversion boundary between the two layers.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Workspace> Workspaces { get; }
    DbSet<Document> Documents { get; }
    DbSet<Chunk> Chunks { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
