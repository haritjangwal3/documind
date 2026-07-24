namespace DocuMind.Domain.Services;

/// <summary>
/// Splits raw extracted document text into overlapping chunks suitable for embedding and
/// retrieval. Pure string manipulation - no I/O, no external dependencies - so it's fully unit
/// testable on its own.
/// </summary>
public static class TextChunker
{
    public const int DefaultMaxChunkChars = 800;
    public const int DefaultOverlapChars = 100;

    /// <summary>
    /// Greedily packs paragraphs into chunks up to <paramref name="maxChunkChars"/>, carrying the
    /// tail of each chunk forward as overlap into the next one so retrieval doesn't lose context
    /// that happened to fall right on a chunk boundary. A single paragraph longer than the max is
    /// hard-split on whitespace so no chunk ever exceeds the limit.
    /// </summary>
    public static IReadOnlyList<string> Chunk(
        string text, int maxChunkChars = DefaultMaxChunkChars, int overlapChars = DefaultOverlapChars)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (maxChunkChars <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxChunkChars), "Must be positive.");
        }

        if (overlapChars < 0 || overlapChars >= maxChunkChars)
        {
            throw new ArgumentOutOfRangeException(nameof(overlapChars), "Must be non-negative and less than maxChunkChars.");
        }

        var paragraphs = SplitIntoParagraphs(text);
        if (paragraphs.Count == 0)
        {
            return [];
        }

        var chunks = new List<string>();
        var current = new System.Text.StringBuilder();

        foreach (var rawParagraph in paragraphs)
        {
            foreach (var paragraph in SplitOversizedParagraph(rawParagraph, maxChunkChars))
            {
                var candidateLength = current.Length + (current.Length > 0 ? 2 : 0) + paragraph.Length;

                if (current.Length > 0 && candidateLength > maxChunkChars)
                {
                    chunks.Add(current.ToString());
                    current = new System.Text.StringBuilder(TakeOverlapTail(current.ToString(), overlapChars));
                }

                if (current.Length > 0)
                {
                    current.Append("\n\n");
                }

                current.Append(paragraph);
            }
        }

        if (current.Length > 0)
        {
            chunks.Add(current.ToString());
        }

        return chunks;
    }

    private static List<string> SplitIntoParagraphs(string text)
    {
        return text
            .Replace("\r\n", "\n")
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim())
            .Where(p => p.Length > 0)
            .ToList();
    }

    /// <summary>Splits a single paragraph on word boundaries if it alone exceeds maxChunkChars.</summary>
    private static IEnumerable<string> SplitOversizedParagraph(string paragraph, int maxChunkChars)
    {
        if (paragraph.Length <= maxChunkChars)
        {
            yield return paragraph;
            yield break;
        }

        var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var piece = new System.Text.StringBuilder();

        foreach (var word in words)
        {
            var candidateLength = piece.Length + (piece.Length > 0 ? 1 : 0) + word.Length;
            if (piece.Length > 0 && candidateLength > maxChunkChars)
            {
                yield return piece.ToString();
                piece.Clear();
            }

            if (piece.Length > 0)
            {
                piece.Append(' ');
            }

            piece.Append(word);
        }

        if (piece.Length > 0)
        {
            yield return piece.ToString();
        }
    }

    private static string TakeOverlapTail(string chunk, int overlapChars)
    {
        if (overlapChars == 0 || chunk.Length <= overlapChars)
        {
            return string.Empty;
        }

        return chunk[^overlapChars..];
    }
}
