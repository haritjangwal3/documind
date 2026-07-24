using System.Text;

namespace DocuMind.Domain.Services;

/// <summary>
/// Turns text into a fixed-length vector using the "hashing trick" (feature hashing): each token
/// is hashed into one of <see cref="Dimensions"/> buckets, which are then L2-normalized into a
/// bag-of-words vector. This is a deliberate, dependency-free stand-in for a real embedding model
/// (e.g. Voyage AI, which Anthropic recommends pairing with Claude, or OpenAI's embeddings API) -
/// it captures lexical overlap well enough to demonstrate the retrieval pipeline end-to-end
/// without requiring a second API key/provider for this portfolio build. Swapping it for a real
/// embedding model only means writing a new IEmbeddingService implementation in Infrastructure;
/// nothing above that interface needs to change.
///
/// Uses FNV-1a rather than string.GetHashCode(), which is randomized per-process in .NET and
/// would make embeddings computed on one run incomparable to embeddings computed on another.
/// </summary>
public static class TextEmbedder
{
    public const int Dimensions = 256;

    public static float[] Embed(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var vector = new float[Dimensions];

        foreach (var token in Tokenize(text))
        {
            var bucket = (int)(Fnv1aHash(token) % Dimensions);
            vector[bucket] += 1f;
        }

        Normalize(vector);
        return vector;
    }

    private static IEnumerable<string> Tokenize(string text)
    {
        var current = new StringBuilder();

        foreach (var ch in text)
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Append(char.ToLowerInvariant(ch));
            }
            else if (current.Length > 0)
            {
                yield return current.ToString();
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            yield return current.ToString();
        }
    }

    private static uint Fnv1aHash(string token)
    {
        const uint offsetBasis = 2166136261;
        const uint prime = 16777619;

        var hash = offsetBasis;
        foreach (var b in Encoding.UTF8.GetBytes(token))
        {
            hash ^= b;
            hash *= prime;
        }

        return hash;
    }

    private static void Normalize(float[] vector)
    {
        double sumOfSquares = 0;
        foreach (var v in vector)
        {
            sumOfSquares += (double)v * v;
        }

        if (sumOfSquares == 0)
        {
            return;
        }

        var magnitude = (float)Math.Sqrt(sumOfSquares);
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= magnitude;
        }
    }
}
