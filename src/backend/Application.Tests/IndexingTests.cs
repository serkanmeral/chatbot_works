using CarbonIT.Helpdesk.Application;
using CarbonIT.Helpdesk.Application.Indexing;

namespace CarbonIT.Helpdesk.Application.Tests;

public sealed class IndexingTests
{
    [Fact]
    public void Html_text_drops_links_scripts_and_styles()
    {
        const string html = """
            <html><head><style>.gizli{color:red}</style><script>var x="https://example.com/script"</script></head>
            <body><a href="https://example.com/gizli">Gorunen</a> Govde</body></html>
            """;

        var text = HtmlText.Extract(html);

        Assert.Contains("Gorunen", text);
        Assert.Contains("Govde", text);
        Assert.DoesNotContain("https://example.com/gizli", text);
        Assert.DoesNotContain("https://example.com/script", text);
        Assert.DoesNotContain(".gizli", text);
    }

    [Fact]
    public void Html_text_keeps_the_page_description()
    {
        const string html = """
            <html><head>
            <meta name="description" content="ISO 14064 ve ISO 14067 kapsamındadır.">
            <script>var x="https://example.com/script"</script>
            </head><body><a href="https://example.com/gizli">Gorunen</a></body></html>
            """;

        var text = HtmlText.Extract(html);

        Assert.Contains("ISO 14064 ve ISO 14067 kapsamındadır.", text);
        Assert.Contains("Gorunen", text);
        Assert.DoesNotContain("https://example.com/script", text);
        Assert.DoesNotContain("https://example.com/gizli", text);
    }

    [Fact]
    public void Module_scripts_stay_on_the_same_host()
    {
        const string html = """
            <script src="/assets/index.js"></script>
            <script src="https://cdn.example.net/tracker.js"></script>
            <a href="https://carbonit.com.tr/fiyat">Fiyat</a>
            """;

        var scripts = HtmlText.ModuleScripts(html, "https://carbonit.com.tr/");

        Assert.Equal(["https://carbonit.com.tr/assets/index.js"], scripts);
    }

    [Fact]
    public void Script_text_keeps_standard_sentences()
    {
        const string script = """
            label:`Hemen Başla`,text:`ISO 14064 ve ISO 14067 kapsamındadır.`
            code:`function(){ return "https://example.com/gizli"; }`
            """;

        var text = JsText.Extract(script);

        Assert.Contains("ISO 14064 ve ISO 14067 kapsamındadır.", text);
        Assert.DoesNotContain("Hemen Başla", text);
        Assert.DoesNotContain("https://example.com/gizli", text);
        Assert.DoesNotContain("function", text);
    }

    [Fact]
    public void Call_annex_kind_is_accepted()
    {
        var entries = SourceRegistryParser.Parse("""
            | Kod | Tür | Yer | Cevapta neyi söyler |
            | --- | --- | --- | --- |
            | `sektor-tablosu` | Çağrı eki | `docs/TAB.33.00.01_Uygun_Bulunmayan_Sektor_ve_Faaliyetler.pdf` | sektör |
            """);

        var entry = Assert.Single(entries);
        Assert.Equal("sektor-tablosu", entry.Code);
        Assert.Equal("cagri_eki", entry.Kind);
        Assert.Equal("docs/TAB.33.00.01_Uygun_Bulunmayan_Sektor_ve_Faaliyetler.pdf", entry.Place);
    }

    [Fact]
    public async Task Indexer_reads_only_the_registered_address()
    {
        var reader = new RecordingReader();
        var index = new MemoryIndex();
        var command = new IndexSources(
            new FixedCatalog(),
            reader,
            new FixedEmbedder(),
            index,
            new FixedClock());

        await command.HandleAsync(CancellationToken.None);

        Assert.Equal(["https://carbonit.com.tr/"], reader.Places);
        Assert.DoesNotContain(index.Chunks, chunk => chunk.Contains("https://example.com/gizli", StringComparison.Ordinal));
        Assert.EndsWith(":sabit", index.Hash);
    }

    [Fact]
    public async Task Missing_embedding_still_keeps_the_text()
    {
        var index = new MemoryIndex();
        var command = new IndexSources(
            new FixedCatalog(),
            new RecordingReader(),
            new MissingEmbedder(),
            index,
            new FixedClock());

        await command.HandleAsync(CancellationToken.None);

        Assert.NotEmpty(index.Chunks);
        Assert.All(index.Embeddings, vector => Assert.Empty(vector));
        Assert.EndsWith(":metinsiz", index.Hash);
    }

    private sealed class FixedCatalog : ISourceCatalog
    {
        public IReadOnlyList<RegistryEntry> Read()
        {
            return [new RegistryEntry("sayfa", "urun", "https://carbonit.com.tr/")];
        }
    }

    private sealed class RecordingReader : ISourceTextReader
    {
        public List<string> Places { get; } = [];

        public Task<string> ReadAsync(string place, CancellationToken cancellationToken)
        {
            Places.Add(place);
            if (place != "https://carbonit.com.tr/")
            {
                throw new InvalidOperationException("Kayıt dışı adres istendi.");
            }

            const string html = """
                <html><body><a href="https://example.com/gizli">Gorunen</a> Govde</body></html>
                """;
            return Task.FromResult(HtmlText.Extract(html));
        }
    }

    private sealed class FixedEmbedder : IEmbedder
    {
        public string Model => "sabit";

        public Task<IReadOnlyList<float[]>> EmbedAsync(
            IReadOnlyList<string> texts,
            EmbeddingRole role,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<float[]> vectors = texts.Select(_ => new[] { 1f, 0f, 0f }).ToArray();
            return Task.FromResult(vectors);
        }
    }

    private sealed class MissingEmbedder : IEmbedder
    {
        public string Model => "";

        public Task<IReadOnlyList<float[]>> EmbedAsync(
            IReadOnlyList<string> texts,
            EmbeddingRole role,
            CancellationToken cancellationToken)
        {
            throw new EmbeddingNotConfiguredException();
        }
    }

    private sealed class MemoryIndex : IKnowledgeIndex
    {
        public List<string> Chunks { get; } = [];

        public List<float[]> Embeddings { get; } = [];

        public string Hash { get; private set; } = "";

        public Task<bool> UpsertAsync(
            RegistryEntry entry,
            string contentHash,
            IReadOnlyList<string> chunks,
            IReadOnlyList<float[]> embeddings,
            DateTimeOffset fetchedAt,
            CancellationToken cancellationToken)
        {
            Hash = contentHash;
            Chunks.AddRange(chunks);
            Embeddings.AddRange(embeddings);
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<IndexedSource>> ListAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<IndexedSource>>([]);
        }
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 11, 29, 0, 0, 0, TimeSpan.Zero);
    }
}
