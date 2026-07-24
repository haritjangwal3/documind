namespace DocuMind.Domain.Services;

/// <summary>
/// Ranks candidate embeddings by cosine similarity to a query embedding. Pure math, no
/// dependencies - the actual "search a vector store" call (Infrastructure) reduces to loading
/// candidates and delegating the ranking here, which keeps the ranking logic itself unit
/// testable without a database.
/// </summary>
public static class VectorSimilarity
{
    public static double CosineSimilarity(float[] a, float[] b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.Length != b.Length)
        {
            throw new ArgumentException("Vectors must have the same dimensionality.");
        }

        double dot = 0, magA = 0, magB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += (double)a[i] * b[i];
            magA += (double)a[i] * a[i];
            magB += (double)b[i] * b[i];
        }

        if (magA == 0 || magB == 0)
        {
            return 0;
        }

        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB));
    }

    /// <summary>Returns the top <paramref name="k"/> candidates by cosine similarity to <paramref name="query"/>, best first.</summary>
    public static IReadOnlyList<T> TopK<T>(
        float[] query, IEnumerable<T> candidates, int k, Func<T, float[]> embeddingSelector)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(embeddingSelector);

        if (k <= 0)
        {
            return [];
        }

        return candidates
            .Select(c => (Item: c, Score: CosineSimilarity(query, embeddingSelector(c))))
            .OrderByDescending(x => x.Score)
            .Take(k)
            .Select(x => x.Item)
            .ToList();
    }
}
