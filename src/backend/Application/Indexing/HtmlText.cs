using System.Net;
using System.Text.RegularExpressions;

namespace CarbonIT.Helpdesk.Application.Indexing;

public static partial class HtmlText
{
    public static string Extract(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return "";
        }

        var body = VisibleText(html);
        var meta = string.Join(" ", ReadMeta(html));
        if (meta.Length == 0)
        {
            return body;
        }

        return string.IsNullOrEmpty(body) ? meta : $"{body} {meta}";
    }

    public static string VisibleText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return "";
        }

        var withoutScripts = ScriptPattern().Replace(html, " ");
        var withoutStyles = StylePattern().Replace(withoutScripts, " ");
        var withoutTags = TagPattern().Replace(withoutStyles, " ");
        var decoded = WebUtility.HtmlDecode(withoutTags);
        return Regex.Replace(decoded, "\\s+", " ").Trim();
    }

    public static IReadOnlyList<string> ModuleScripts(string? html, string pageUrl)
    {
        if (string.IsNullOrWhiteSpace(html) || !Uri.TryCreate(pageUrl, UriKind.Absolute, out var page))
        {
            return [];
        }

        var scripts = new List<string>();
        foreach (Match match in ScriptSrcPattern().Matches(html))
        {
            var raw = WebUtility.HtmlDecode((match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value).Trim());
            if (!Uri.TryCreate(page, raw, out var script))
            {
                continue;
            }

            if (script.Scheme != Uri.UriSchemeHttp && script.Scheme != Uri.UriSchemeHttps)
            {
                continue;
            }

            if (!string.Equals(script.Host, page.Host, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            scripts.Add(script.AbsoluteUri);
        }

        return scripts;
    }

    private static IEnumerable<string> ReadMeta(string html)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in MetaPattern().Matches(html))
        {
            var tag = match.Value;
            var name = Attribute(tag, "name") ?? Attribute(tag, "property");
            if (name is not ("description" or "og:description" or "keywords"))
            {
                continue;
            }

            var content = Attribute(tag, "content");
            if (string.IsNullOrWhiteSpace(content))
            {
                continue;
            }

            var text = Regex.Replace(WebUtility.HtmlDecode(content), "\\s+", " ").Trim();
            if (text.Length > 0 && seen.Add(text))
            {
                yield return text;
            }
        }
    }

    private static string? Attribute(string tag, string name)
    {
        var match = Regex.Match(
            tag,
            $"""\b{name}\s*=\s*(?:"([^"]*)"|'([^']*)')""",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            return null;
        }

        return match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
    }

    [GeneratedRegex("<script\\b[^>]*>.*?</script>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ScriptPattern();

    [GeneratedRegex("<style\\b[^>]*>.*?</style>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex StylePattern();

    [GeneratedRegex("<[^>]+>", RegexOptions.Singleline)]
    private static partial Regex TagPattern();

    [GeneratedRegex("<meta\\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex MetaPattern();

    [GeneratedRegex("<script\\b[^>]*\\bsrc\\s*=\\s*(?:\"([^\"]+)\"|'([^']+)')", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ScriptSrcPattern();
}
