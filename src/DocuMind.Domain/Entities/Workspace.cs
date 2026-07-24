using DocuMind.Domain.Common;

namespace DocuMind.Domain.Entities;

/// <summary>A document collection a user asks questions against. Single-workspace-per-user for this demo.</summary>
public class Workspace : BaseEntity
{
    private Workspace() { } // EF Core

    public Workspace(string name)
    {
        Name = name;
    }

    public string Name { get; private set; } = null!;

    public ICollection<Document> Documents { get; private set; } = new List<Document>();
}
