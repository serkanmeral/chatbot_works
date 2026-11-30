using CarbonIT.Helpdesk.Application.Answering;
using CarbonIT.Helpdesk.Application.Indexing;
using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace CarbonIT.Helpdesk.Infrastructure.Answering;

public sealed class ChunkSearch : IChunkSearch
{
    private readonly Persistence.HelpdeskDbContext _db;
    private readonly IEmbedder _embedder;
    private readonly bool _useVector;

    public ChunkSearch(Persistence.HelpdeskDbContext db, IEmbedder embedder, bool useVector)
    {
        _db = db;
        _embedder = embedder;
        _useVector = useVector;
    }

    public async Task<IReadOnlyList<Passage>> SearchAsync(string question, CancellationToken cancellationToken)
    {
        var textHits = await SearchTextAsync(question, cancellationToken);
        if (!_useVector)
        {
            return textHits;
        }

        try
        {
            var vectors = await _embedder.EmbedAsync([question], EmbeddingRole.Query, cancellationToken);
            if (vectors.Count != 1 || vectors[0].Length == 0)
            {
                return textHits;
            }

            var vectorHits = await SearchVectorAsync(vectors[0], cancellationToken);
            return Merge(textHits, vectorHits);
        }
        catch (EmbeddingNotConfiguredException)
        {
            return textHits;
        }
        catch (Exception)
        {
            return textHits;
        }
    }

    private async Task<IReadOnlyList<Passage>> SearchTextAsync(string question, CancellationToken cancellationToken)
    {
        var tokens = SearchTokens.For(question);
        var query = string.Join(" | ", tokens);
        if (query.Length == 0)
        {
            return [];
        }

        var rows = await _db.Database.SqlQuery<ChunkSearchRow>(
            $"""
            SELECT s.code AS "Code", c.body AS "Body"
            FROM knowledge_chunks AS c
            INNER JOIN knowledge_sources AS s ON s."Id" = c.source_id
            WHERE c.search_vector @@ to_tsquery('simple', {query})
            ORDER BY ts_rank(c.search_vector, to_tsquery('simple', {query})) DESC
            LIMIT 12
            """).ToListAsync(cancellationToken);

        var grounded = rows
            .Select(row => new Passage(row.Code, row.Body))
            .Where(passage => SearchTokens.Grounds(passage.Body, tokens))
            .ToList();
        if (tokens.Contains("kobi", StringComparer.Ordinal))
        {
            grounded = grounded
                .OrderByDescending(passage => passage.Body.Contains("başvurabilecek", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (QuestionSignals.AsksForPreApplicationDate(question))
        {
            grounded = grounded
                .OrderByDescending(passage => CardFigureRedactor.HasCalendar(passage.Body))
                .ToList();
        }

        return grounded.Take(4).ToArray();
    }

    private async Task<IReadOnlyList<Passage>> SearchVectorAsync(float[] embedding, CancellationToken cancellationToken)
    {
        var vector = new Vector(embedding);
        var rows = await _db.Database.SqlQuery<ChunkSearchRow>(
            $"""
            SELECT s.code AS "Code", c.body AS "Body"
            FROM knowledge_chunks AS c
            INNER JOIN knowledge_sources AS s ON s."Id" = c.source_id
            WHERE (c.embedding <=> {vector}) <= 0.45
            ORDER BY c.embedding <=> {vector}
            LIMIT 4
            """).ToListAsync(cancellationToken);

        return rows.Select(row => new Passage(row.Code, row.Body)).ToArray();
    }

    private static IReadOnlyList<Passage> Merge(IReadOnlyList<Passage> first, IReadOnlyList<Passage> second)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<Passage>();
        foreach (var passage in first.Concat(second))
        {
            if (seen.Add(passage.SourceCode + "\n" + passage.Body))
            {
                result.Add(passage);
            }

            if (result.Count == 4)
            {
                break;
            }
        }

        return result;
    }
}

public sealed class ChunkSearchRow
{
    public string Code { get; set; } = "";

    public string Body { get; set; } = "";
}
