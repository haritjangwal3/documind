using DocuMind.Domain.Services;
using Shouldly;
using Xunit;

namespace DocuMind.Domain.Tests.Services;

public class VectorSimilarityTests
{
    [Fact]
    public void CosineSimilarity_ReturnsOne_ForIdenticalVectors()
    {
        float[] vector = [1, 2, 3];

        VectorSimilarity.CosineSimilarity(vector, vector).ShouldBe(1.0, tolerance: 0.0001);
    }

    [Fact]
    public void CosineSimilarity_ReturnsZero_ForOrthogonalVectors()
    {
        float[] a = [1, 0];
        float[] b = [0, 1];

        VectorSimilarity.CosineSimilarity(a, b).ShouldBe(0.0, tolerance: 0.0001);
    }

    [Fact]
    public void CosineSimilarity_ReturnsNegativeOne_ForOppositeVectors()
    {
        float[] a = [1, 0];
        float[] b = [-1, 0];

        VectorSimilarity.CosineSimilarity(a, b).ShouldBe(-1.0, tolerance: 0.0001);
    }

    [Fact]
    public void CosineSimilarity_ReturnsZero_WhenEitherVectorIsAllZeros()
    {
        float[] zero = [0, 0, 0];
        float[] nonZero = [1, 2, 3];

        VectorSimilarity.CosineSimilarity(zero, nonZero).ShouldBe(0.0);
    }

    [Fact]
    public void CosineSimilarity_Throws_ForMismatchedDimensions()
    {
        Should.Throw<ArgumentException>(() => VectorSimilarity.CosineSimilarity([1, 2], [1, 2, 3]));
    }

    [Fact]
    public void TopK_ReturnsBestMatchesFirst()
    {
        var query = new float[] { 1, 0 };
        var candidates = new[]
        {
            ("far", new float[] { -1, 0 }),
            ("exact", new float[] { 1, 0 }),
            ("close", new float[] { 0.9f, 0.1f }),
        };

        var result = VectorSimilarity.TopK(query, candidates, k: 2, c => c.Item2);

        result.Select(r => r.Item1).ShouldBe(["exact", "close"]);
    }

    [Fact]
    public void TopK_ReturnsEmpty_WhenKIsZeroOrNegative()
    {
        var candidates = new[] { ("a", new float[] { 1, 0 }) };

        VectorSimilarity.TopK(new float[] { 1, 0 }, candidates, k: 0, c => c.Item2).ShouldBeEmpty();
        VectorSimilarity.TopK(new float[] { 1, 0 }, candidates, k: -1, c => c.Item2).ShouldBeEmpty();
    }

    [Fact]
    public void TopK_ReturnsFewerThanK_WhenNotEnoughCandidates()
    {
        var candidates = new[] { ("only", new float[] { 1, 0 }) };

        var result = VectorSimilarity.TopK(new float[] { 1, 0 }, candidates, k: 5, c => c.Item2);

        result.Count.ShouldBe(1);
    }
}
