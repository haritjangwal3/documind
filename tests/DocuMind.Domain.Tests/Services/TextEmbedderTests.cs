using DocuMind.Domain.Services;
using Shouldly;
using Xunit;

namespace DocuMind.Domain.Tests.Services;

public class TextEmbedderTests
{
    [Fact]
    public void Embed_ReturnsFixedDimensionVector()
    {
        var vector = TextEmbedder.Embed("some sample text");

        vector.Length.ShouldBe(TextEmbedder.Dimensions);
    }

    [Fact]
    public void Embed_IsDeterministic_AcrossCalls()
    {
        var first = TextEmbedder.Embed("The quick brown fox jumps over the lazy dog");
        var second = TextEmbedder.Embed("The quick brown fox jumps over the lazy dog");

        first.ShouldBe(second);
    }

    [Fact]
    public void Embed_IsCaseInsensitive()
    {
        var lower = TextEmbedder.Embed("hello world");
        var upper = TextEmbedder.Embed("HELLO WORLD");

        lower.ShouldBe(upper);
    }

    [Fact]
    public void Embed_ProducesUnitLengthVector_ForNonEmptyText()
    {
        var vector = TextEmbedder.Embed("some words here");

        var magnitude = Math.Sqrt(vector.Sum(v => (double)v * v));
        magnitude.ShouldBe(1.0, tolerance: 0.0001);
    }

    [Fact]
    public void Embed_ReturnsZeroVector_ForTextWithNoTokens()
    {
        var vector = TextEmbedder.Embed("   ---   ...   ");

        vector.ShouldAllBe(v => v == 0f);
    }

    [Fact]
    public void Embed_SimilarTexts_AreMoreSimilarThanUnrelatedTexts()
    {
        var a = TextEmbedder.Embed("The cat sat on the mat in the sun");
        var b = TextEmbedder.Embed("A cat sat on a mat near the sunny window");
        var unrelated = TextEmbedder.Embed("Quarterly financial reports show revenue growth");

        var similarScore = VectorSimilarity.CosineSimilarity(a, b);
        var unrelatedScore = VectorSimilarity.CosineSimilarity(a, unrelated);

        similarScore.ShouldBeGreaterThan(unrelatedScore);
    }
}
