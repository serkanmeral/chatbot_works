using System.Text.RegularExpressions;

namespace CarbonIT.Helpdesk.Application.Answering;

public static class SearchTokens
{
    private static readonly HashSet<string> StrongShortTokens = new(StringComparer.Ordinal)
    {
        "skdm", "cbam", "iso",
    };

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "nedir", "nasıl", "nasil", "hangi", "için", "icin", "ile", "bir", "bu", "şu", "su",
        "ve", "veya", "da", "de", "mi", "mı", "mu", "mü", "ne", "kadar", "daha", "çok", "cok",
        "var", "yok", "neler", "kim", "kime", "neden", "bugün", "bugun",
    };

    public static string[] For(string question)
    {
        var tokens = Regex.Matches(question, @"[\p{L}\p{N}]+")
            .Select(match => match.Value.ToLowerInvariant())
            .Where(token => token.Length > 1 && !StopWords.Contains(token))
            .Distinct(StringComparer.Ordinal)
            .Take(8)
            .ToArray();

        var expanded = new List<string>(tokens);
        foreach (var token in tokens)
        {
            var stem = PossessiveStem(token);
            if (stem is not null
                && !StopWords.Contains(stem)
                && !expanded.Contains(stem, StringComparer.Ordinal))
            {
                expanded.Add(stem);
            }
        }

        var asksWho = tokens.Any(token => token.StartsWith("kimler", StringComparison.Ordinal));
        var asksSupport = tokens.Any(token => token.StartsWith("teşvik", StringComparison.Ordinal));
        if (asksWho || asksSupport)
        {
            Add(expanded, "destek");
        }

        if (asksWho)
        {
            Add(expanded, "kobi");
        }

        if (QuestionSignals.AsksForPreApplicationDate(question))
        {
            Add(expanded, "başvuru");
        }

        return expanded.ToArray();
    }

    public static bool Grounds(string body, IReadOnlyList<string> tokens)
    {
        var hits = tokens.Where(token => ContainsWord(body, token)).ToArray();
        if (hits.Length >= 2)
        {
            return true;
        }

        return hits.Length == 1 && IsStrong(hits[0]);
    }

    private static bool IsStrong(string token)
    {
        return token.Length >= 5 || token.Any(char.IsDigit) || StrongShortTokens.Contains(token);
    }

    private static bool ContainsWord(string body, string token)
    {
        return Regex.IsMatch(
            body,
            $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(token)}(?![\p{{L}}\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static void Add(List<string> tokens, string token)
    {
        if (!tokens.Contains(token, StringComparer.Ordinal))
        {
            tokens.Add(token);
        }
    }

    private static string? PossessiveStem(string token)
    {
        if (token.Length < 6 || token.Any(char.IsDigit))
        {
            return null;
        }

        if (token[^1] is not ('i' or 'ı' or 'u' or 'ü'))
        {
            return null;
        }

        var stem = token[..^1];
        if (stem.Length < 4 || IsVowel(stem[^1]))
        {
            return null;
        }

        return stem;
    }

    private static bool IsVowel(char value)
    {
        return value is 'a' or 'e' or 'ı' or 'i' or 'o' or 'ö' or 'u' or 'ü';
    }
}
