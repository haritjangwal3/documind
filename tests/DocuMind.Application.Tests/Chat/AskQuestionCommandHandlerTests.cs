using DocuMind.Application.Chat.Commands;
using DocuMind.Application.Common.Interfaces;
using DocuMind.Domain.Entities;
using Moq;
using Shouldly;
using Xunit;

namespace DocuMind.Application.Tests.Chat;

public class AskQuestionCommandHandlerTests
{
    private static Chunk MakeChunk(Guid documentId, int index, string content, float[] embedding) =>
        new(documentId, index, content, embedding);

    [Fact]
    public async Task Handle_ReturnsFallbackMessage_WhenNoReadyDocumentsExist()
    {
        var db = TestApplicationDbContext.Create();
        var embeddingMock = new Mock<IEmbeddingService>();
        var chatMock = new Mock<IChatCompletionService>();
        var handler = new AskQuestionCommandHandler(db, embeddingMock.Object, chatMock.Object);

        var result = await handler.Handle(
            new AskQuestionCommand(Guid.NewGuid(), null, "What's in the report?"), CancellationToken.None);

        result.Citations.ShouldBeEmpty();
        result.Answer.ShouldContain("no ready documents");

        embeddingMock.Verify(e => e.EmbedAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        chatMock.Verify(
            c => c.AskAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<RetrievedChunkContext>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_RetrievesTopMatchingChunk_AndMapsCitationBackFromSourceNumber()
    {
        var db = TestApplicationDbContext.Create();
        var workspace = new Workspace("Default");
        var document = new Document(workspace.Id, "handbook.txt", "text/plain", "irrelevant"u8.ToArray());
        document.MarkReady();

        // Two chunks with orthogonal embeddings so ranking against the query is unambiguous.
        var relevantChunk = MakeChunk(document.Id, 0, "Vacation policy: 20 days per year.", [1f, 0f]);
        var irrelevantChunk = MakeChunk(document.Id, 1, "Parking policy: garage B.", [0f, 1f]);

        db.Workspaces.Add(workspace);
        db.Documents.Add(document);
        db.Chunks.AddRange(relevantChunk, irrelevantChunk);
        await db.SaveChangesAsync(CancellationToken.None);

        var embeddingMock = new Mock<IEmbeddingService>();
        embeddingMock.Setup(e => e.EmbedAsync("How many vacation days do I get?", It.IsAny<CancellationToken>()))
            .ReturnsAsync([1f, 0f]); // matches relevantChunk exactly

        var chatMock = new Mock<IChatCompletionService>();
        chatMock
            .Setup(c => c.AskAsync(
                "How many vacation days do I get?",
                It.IsAny<IReadOnlyList<RetrievedChunkContext>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatCompletionResult("You get 20 days per year.", [1]));

        var handler = new AskQuestionCommandHandler(db, embeddingMock.Object, chatMock.Object);

        var result = await handler.Handle(
            new AskQuestionCommand(workspace.Id, null, "How many vacation days do I get?"), CancellationToken.None);

        result.Answer.ShouldBe("You get 20 days per year.");
        result.Citations.Count.ShouldBe(1);
        result.Citations[0].ChunkIndex.ShouldBe(0);
        result.Citations[0].DocumentName.ShouldBe("handbook.txt");
    }

    [Fact]
    public async Task Handle_ExcludesChunksFromDocumentsNotYetReady()
    {
        var db = TestApplicationDbContext.Create();
        var workspace = new Workspace("Default");
        var stillProcessing = new Document(workspace.Id, "draft.txt", "text/plain", "x"u8.ToArray());
        // Not marked ready - stays in Queued status.

        db.Workspaces.Add(workspace);
        db.Documents.Add(stillProcessing);
        db.Chunks.Add(MakeChunk(stillProcessing.Id, 0, "some content", [1f, 0f]));
        await db.SaveChangesAsync(CancellationToken.None);

        var embeddingMock = new Mock<IEmbeddingService>();
        var chatMock = new Mock<IChatCompletionService>();
        var handler = new AskQuestionCommandHandler(db, embeddingMock.Object, chatMock.Object);

        var result = await handler.Handle(
            new AskQuestionCommand(workspace.Id, null, "anything"), CancellationToken.None);

        result.Answer.ShouldContain("no ready documents");
    }

    [Fact]
    public async Task Handle_ScopesToRequestedDocument_WhenDocumentIdProvided()
    {
        var db = TestApplicationDbContext.Create();
        var workspace = new Workspace("Default");
        var docA = new Document(workspace.Id, "a.txt", "text/plain", "x"u8.ToArray());
        docA.MarkReady();
        var docB = new Document(workspace.Id, "b.txt", "text/plain", "x"u8.ToArray());
        docB.MarkReady();

        db.Workspaces.Add(workspace);
        db.Documents.AddRange(docA, docB);
        db.Chunks.Add(MakeChunk(docA.Id, 0, "from A", [1f, 0f]));
        db.Chunks.Add(MakeChunk(docB.Id, 0, "from B", [1f, 0f]));
        await db.SaveChangesAsync(CancellationToken.None);

        var embeddingMock = new Mock<IEmbeddingService>();
        embeddingMock.Setup(e => e.EmbedAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync([1f, 0f]);

        IReadOnlyList<RetrievedChunkContext>? capturedContext = null;
        var chatMock = new Mock<IChatCompletionService>();
        chatMock
            .Setup(c => c.AskAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<RetrievedChunkContext>>(), It.IsAny<CancellationToken>()))
            .Callback<string, IReadOnlyList<RetrievedChunkContext>, CancellationToken>((_, ctx, _) => capturedContext = ctx)
            .ReturnsAsync(new ChatCompletionResult("answer", []));

        var handler = new AskQuestionCommandHandler(db, embeddingMock.Object, chatMock.Object);

        await handler.Handle(new AskQuestionCommand(workspace.Id, docA.Id, "question"), CancellationToken.None);

        capturedContext.ShouldNotBeNull();
        capturedContext!.Count.ShouldBe(1);
        capturedContext[0].DocumentName.ShouldBe("a.txt");
    }
}
