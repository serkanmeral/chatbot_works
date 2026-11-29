namespace CarbonIT.Helpdesk.Domain.Indexing;

public static class TextChunker
{
    public const int DefaultSize = 1200;

    public static IReadOnlyList<string> Split(string? text, int size = DefaultSize)
    {
        if (size < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        var normalized = TextNormalizer.Normalize(text);
        if (normalized.Length == 0)
        {
            return [];
        }

        var chunks = new List<string>();
        var start = 0;
        while (start < normalized.Length)
        {
            var length = Math.Min(size, normalized.Length - start);
            chunks.Add(normalized.Substring(start, length));
            start += length;
        }

        return chunks;
    }
}
