using CarbonIT.Helpdesk.Application.Indexing;
using CarbonIT.Helpdesk.Domain.Indexing;
using Microsoft.EntityFrameworkCore;

namespace CarbonIT.Helpdesk.Infrastructure.Persistence;

public sealed class KnowledgeIndex : IKnowledgeIndex
{
    private readonly HelpdeskDbContext _db;

    public KnowledgeIndex(HelpdeskDbContext db)
    {
        _db = db;
    }

    public async Task<bool> UpsertAsync(
        RegistryEntry entry,
        string contentHash,
        IReadOnlyList<string> chunks,
        IReadOnlyList<float[]> embeddings,
        DateTimeOffset fetchedAt,
        CancellationToken cancellationToken)
    {
        if (chunks.Count != embeddings.Count)
        {
            throw new InvalidOperationException("Parça ve gömme sayıları eşit değil.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await _db.KnowledgeSources.FirstOrDefaultAsync(source => source.Code == entry.Code, cancellationToken);
        if (existing is not null && existing.ContentHash == contentHash)
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        var source = existing;
        if (source is null)
        {
            source = KnowledgeSource.Create(entry.Code, entry.Kind, entry.Place, contentHash, fetchedAt);
            _db.KnowledgeSources.Add(source);
        }
        else
        {
            await _db.KnowledgeChunks.Where(chunk => chunk.SourceId == source.Id).ExecuteDeleteAsync(cancellationToken);
            source.NoteFetch(entry.Place, contentHash, fetchedAt);
        }

        for (var position = 0; position < chunks.Count; position++)
        {
            _db.KnowledgeChunks.Add(KnowledgeChunk.Create(source.Id, position, chunks[position], embeddings[position]));
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<IndexedSource>> ListAsync(CancellationToken cancellationToken)
    {
        var sources = await _db.KnowledgeSources.OrderBy(source => source.Code).ToListAsync(cancellationToken);
        var counts = await _db.KnowledgeChunks
            .GroupBy(chunk => chunk.SourceId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var countBySource = counts.ToDictionary(item => item.Key, item => item.Count);

        return sources
            .Select(source => new IndexedSource(
                source.Code,
                source.Kind,
                countBySource.GetValueOrDefault(source.Id)))
            .ToArray();
    }
}
