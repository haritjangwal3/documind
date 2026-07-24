using DocuMind.Application.Common.Interfaces;
using DocuMind.Application.Documents.Commands;
using DocuMind.Domain.Entities;
using Moq;
using Shouldly;
using Xunit;

namespace DocuMind.Application.Tests.Documents;

public class UploadDocumentCommandHandlerTests
{
    [Fact]
    public async Task Handle_CreatesQueuedDocument_AndEnqueuesIngestion()
    {
        var db = TestApplicationDbContext.Create();
        var workspace = new Workspace("Default");
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync(CancellationToken.None);

        var queueMock = new Mock<IIngestionQueue>();
        var handler = new UploadDocumentCommandHandler(db, queueMock.Object);

        var content = "Hello world"u8.ToArray();
        var command = new UploadDocumentCommand(workspace.Id, "notes.txt", "text/plain", content);

        var result = await handler.Handle(command, CancellationToken.None);

        result.FileName.ShouldBe("notes.txt");
        result.Status.ShouldBe("Queued");

        db.Documents.Count().ShouldBe(1);
        var stored = db.Documents.Single();
        stored.RawContent.ShouldBe(content);

        queueMock.Verify(q => q.QueueDocument(result.Id), Times.Once);
    }
}
