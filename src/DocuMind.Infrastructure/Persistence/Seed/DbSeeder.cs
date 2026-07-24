using System.Text;
using DocuMind.Domain.Entities;
using DocuMind.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace DocuMind.Infrastructure.Persistence.Seed;

/// <summary>
/// Creates the single default workspace and pre-ingests one sample document synchronously (not
/// via the background queue) so a fresh `docker compose up` has something to ask questions about
/// immediately, instead of an empty library. No-ops if a workspace already exists.
/// </summary>
public static class DbSeeder
{
    public const string DefaultWorkspaceName = "Default Workspace";

    private const string SampleDocumentText = """
        DocuMind Employee Handbook (Sample)

        Remote Work Policy
        Employees may work remotely up to three days per week. Remote work requests must be
        approved by a direct manager at least one week in advance. Core collaboration hours are
        10am to 3pm in the employee's local timezone.

        Paid Time Off
        Full-time employees accrue 18 days of paid time off (PTO) per year, accrued monthly.
        Unused PTO up to 5 days may roll over into the following calendar year. PTO requests
        should be submitted at least two weeks in advance for anything longer than three
        consecutive days.

        Expense Reimbursement
        Business expenses under $100 can be submitted directly through the expense portal with a
        receipt attached. Expenses over $100 require prior written approval from a manager.
        Reimbursements are processed within 10 business days of submission.

        Equipment Policy
        New employees receive a laptop and a one-time $300 home office stipend during their first
        month. Equipment remains company property and must be returned within 14 days of
        departure.
        """;

    public static async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Workspaces.AnyAsync(cancellationToken))
        {
            return;
        }

        var workspace = new Workspace(DefaultWorkspaceName);
        db.Workspaces.Add(workspace);

        var document = new Document(
            workspace.Id, "employee-handbook-sample.txt", "text/plain", Encoding.UTF8.GetBytes(SampleDocumentText));
        document.MarkParsing();
        document.MarkEmbedding();

        var chunkTexts = TextChunker.Chunk(SampleDocumentText);
        for (var i = 0; i < chunkTexts.Count; i++)
        {
            document.Chunks.Add(new Chunk(document.Id, i, chunkTexts[i], TextEmbedder.Embed(chunkTexts[i])));
        }

        document.MarkReady();
        db.Documents.Add(document);

        await db.SaveChangesAsync(cancellationToken);
    }
}
