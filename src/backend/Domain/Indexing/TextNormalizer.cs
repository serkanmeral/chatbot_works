namespace CarbonIT.Helpdesk.Domain.Indexing;

public static class TextNormalizer
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        return text
            .Replace("\0", "")
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Trim();
    }
}
