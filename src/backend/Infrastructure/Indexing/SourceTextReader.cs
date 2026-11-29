using CarbonIT.Helpdesk.Application.Indexing;
using UglyToad.PdfPig;

namespace CarbonIT.Helpdesk.Infrastructure.Indexing;

public sealed class SourceTextReader : ISourceTextReader
{
    private readonly HttpClient _pages;
    private readonly SourcePathResolver _paths;

    public SourceTextReader(HttpClient pages, SourcePathResolver paths)
    {
        _pages = pages;
        _paths = paths;
    }

    public async Task<string> ReadAsync(string place, CancellationToken cancellationToken)
    {
        if (place.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || place.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var html = await _pages.GetStringAsync(place, cancellationToken);
                var text = HtmlText.Extract(html);
                if (HtmlText.VisibleText(html).Length >= 200)
                {
                    return text;
                }

                foreach (var script in HtmlText.ModuleScripts(html, place).Take(2))
                {
                    try
                    {
                        var module = await _pages.GetStringAsync(script, cancellationToken);
                        var extra = JsText.Extract(module);
                        if (extra.Length > 0)
                        {
                            text = string.IsNullOrEmpty(text) ? extra : text + "\n" + extra;
                        }
                    }
                    catch (HttpRequestException)
                    {
                    }
                }

                return text;
            }
            catch (HttpRequestException)
            {
                throw new SourceUnavailableException("Kayıtlı sayfa alınamadı.");
            }
        }

        var path = _paths.Resolve(place);
        if (path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return ReadPdf(path);
        }

        return await File.ReadAllTextAsync(path, cancellationToken);
    }

    private static string ReadPdf(string path)
    {
        using var document = PdfDocument.Open(path);
        return string.Join('\n', document.GetPages().Select(page => page.Text));
    }
}
