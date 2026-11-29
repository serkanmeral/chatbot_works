using System.Text.RegularExpressions;

namespace CarbonIT.Helpdesk.Application.Indexing;

public static partial class JsText
{
    public static string Extract(string? script)
    {
        if (string.IsNullOrWhiteSpace(script))
        {
            return "";
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var lines = new List<string>();
        foreach (Match match in LiteralPattern().Matches(script))
        {
            var text = Regex.Replace(match.Groups[1].Value, "\\s+", " ").Trim();
            if (!Keep(text) || !seen.Add(text))
            {
                continue;
            }

            lines.Add(text);
        }

        return string.Join("\n", lines);
    }

    private static bool Keep(string text)
    {
        if (text.Length < 3 || text.Length > 500)
        {
            return false;
        }

        if (CodePattern().IsMatch(text) || !StandardPattern().IsMatch(text) || !TurkishPattern().IsMatch(text))
        {
            return false;
        }

        var letters = LetterPattern().Matches(text).Count;
        return letters >= 3 && letters / (double)text.Length >= 0.5;
    }

    [GeneratedRegex("`([^`]{3,500})`", RegexOptions.CultureInvariant)]
    private static partial Regex LiteralPattern();

    [GeneratedRegex("[=;{}()<>\\\\]|&&|\\|\\||https?://", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();

    [GeneratedRegex("ISO\\s*1406|standartları", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex StandardPattern();

    [GeneratedRegex("[çğıöşüÇĞİÖŞÜıİ]", RegexOptions.CultureInvariant)]
    private static partial Regex TurkishPattern();

    [GeneratedRegex("\\p{L}", RegexOptions.CultureInvariant)]
    private static partial Regex LetterPattern();
}
