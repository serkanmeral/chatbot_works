using CarbonIT.Helpdesk.Application;
using CarbonIT.Helpdesk.Domain.Indexing;

namespace CarbonIT.Helpdesk.Application.Indexing;

public static class SourceRegistryParser
{
    private static readonly Dictionary<string, string> Kinds = new(StringComparer.Ordinal)
    {
        ["Eğitim anlatımı"] = "tanitim",
        ["Çağrı"] = "cagri",
        ["Çağrı eki"] = "cagri_eki",
        ["Resmi program"] = "resmi_program",
        ["Ürün"] = "urun",
        ["Kurum kimliği"] = "kurum",
    };

    public static IReadOnlyList<RegistryEntry> Parse(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return [];
        }

        var entries = new List<RegistryEntry>();
        foreach (var rawLine in markdown.Split('\n'))
        {
            var line = rawLine.Trim();
            if (!line.StartsWith('|') || line.Contains("---", StringComparison.Ordinal))
            {
                continue;
            }

            var cells = line.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (cells.Length < 3 || cells[0] == "Kod")
            {
                continue;
            }

            var code = cells[0].Trim('`').Trim();
            var kindLabel = cells[1].Trim();
            var place = cells[2].Trim('`').Trim();
            if (!Kinds.TryGetValue(kindLabel, out var kind))
            {
                throw new InvalidOperationException($"Bilinmeyen kaynak türü: {kindLabel}");
            }

            entries.Add(new RegistryEntry(code, kind, place));
        }

        return entries;
    }
}

public sealed class IndexSources
{
    private readonly ISourceCatalog _catalog;
    private readonly ISourceTextReader _reader;
    private readonly IEmbedder _embedder;
    private readonly IKnowledgeIndex _index;
    private readonly IClock _clock;

    public IndexSources(
        ISourceCatalog catalog,
        ISourceTextReader reader,
        IEmbedder embedder,
        IKnowledgeIndex index,
        IClock clock)
    {
        _catalog = catalog;
        _reader = reader;
        _embedder = embedder;
        _index = index;
        _clock = clock;
    }

    public async Task<IndexReport> HandleAsync(CancellationToken cancellationToken)
    {
        var indexed = 0;
        var unchanged = 0;
        foreach (var entry in _catalog.Read())
        {
            var text = TextNormalizer.Normalize(await _reader.ReadAsync(entry.Place, cancellationToken));
            var hash = ContentHash.Compute(text);
            var chunks = TextChunker.Split(text);
            IReadOnlyList<float[]> embeddings;
            if (chunks.Count == 0)
            {
                embeddings = [];
            }
            else
            {
                try
                {
                    embeddings = await _embedder.EmbedAsync(chunks, EmbeddingRole.Document, cancellationToken);
                    if (string.IsNullOrWhiteSpace(_embedder.Model))
                    {
                        throw new EmbeddingNotConfiguredException();
                    }

                    hash += ":" + _embedder.Model.Trim();
                }
                catch (EmbeddingNotConfiguredException)
                {
                    hash += ":metinsiz";
                    embeddings = chunks.Select(_ => Array.Empty<float>()).ToArray();
                }
            }
            var wrote = await _index.UpsertAsync(entry, hash, chunks, embeddings, _clock.UtcNow, cancellationToken);
            if (wrote)
            {
                indexed++;
            }
            else
            {
                unchanged++;
            }
        }

        var sources = await _index.ListAsync(cancellationToken);
        return new IndexReport(indexed, unchanged, sources.Sum(source => source.Chunks), sources);
    }
}

public sealed record IndexReport(
    int Indexed,
    int Unchanged,
    int Chunks,
    IReadOnlyList<IndexedSource> Sources);
