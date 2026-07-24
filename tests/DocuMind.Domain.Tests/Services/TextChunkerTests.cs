using DocuMind.Domain.Services;
using Shouldly;
using Xunit;

namespace DocuMind.Domain.Tests.Services;

public class TextChunkerTests
{
    [Fact]
    public void Chunk_ReturnsEmpty_ForEmptyText()
    {
        TextChunker.Chunk("").ShouldBeEmpty();
    }

    [Fact]
    public void Chunk_ReturnsSingleChunk_WhenTextFitsWithinLimit()
    {
        var text = "First paragraph.\n\nSecond paragraph.";

        var chunks = TextChunker.Chunk(text, maxChunkChars: 200, overlapChars: 20);

        chunks.Count.ShouldBe(1);
        chunks[0].ShouldContain("First paragraph.");
        chunks[0].ShouldContain("Second paragraph.");
    }

    [Fact]
    public void Chunk_SplitsIntoMultipleChunks_WhenTextExceedsLimit()
    {
        var paragraphs = Enumerable.Range(1, 10).Select(i => $"Paragraph number {i} with some filler content to add length.");
        var text = string.Join("\n\n", paragraphs);

        var chunks = TextChunker.Chunk(text, maxChunkChars: 150, overlapChars: 20);

        chunks.Count.ShouldBeGreaterThan(1);
        chunks.ShouldAllBe(c => c.Length <= 150 + 20); // overlap can push slightly over the raw max
    }

    [Fact]
    public void Chunk_NeverProducesAChunkLongerThanMaxPlusOverlap_EvenForOneHugeParagraph()
    {
        var hugeParagraph = string.Join(" ", Enumerable.Range(1, 500).Select(i => $"word{i}"));

        var chunks = TextChunker.Chunk(hugeParagraph, maxChunkChars: 100, overlapChars: 10);

        chunks.Count.ShouldBeGreaterThan(1);
        chunks.ShouldAllBe(c => c.Length <= 100 + 10);
    }

    [Fact]
    public void Chunk_CarriesOverlapTailForward_IntoTheNextChunk()
    {
        var text = "AAAAAAAAAA BBBBBBBBBB\n\nCCCCCCCCCC DDDDDDDDDD\n\nEEEEEEEEEE FFFFFFFFFF";

        var chunks = TextChunker.Chunk(text, maxChunkChars: 25, overlapChars: 10);

        chunks.Count.ShouldBeGreaterThan(1);
        // The tail of chunk N should reappear at the start of chunk N+1.
        var tailOfFirst = chunks[0][^10..];
        chunks[1].ShouldStartWith(tailOfFirst);
    }

    [Fact]
    public void Chunk_Throws_ForInvalidOverlap()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => TextChunker.Chunk("text", maxChunkChars: 100, overlapChars: 100));
        Should.Throw<ArgumentOutOfRangeException>(() => TextChunker.Chunk("text", maxChunkChars: 100, overlapChars: -1));
    }
}
