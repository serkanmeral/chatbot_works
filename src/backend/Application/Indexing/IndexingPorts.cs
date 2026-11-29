namespace CarbonIT.Helpdesk.Application.Indexing;

public sealed record RegistryEntry(string Code, string Kind, string Place);

public interface ISourceCatalog
{
    IReadOnlyList<RegistryEntry> Read();
}

public interface ISourceTextReader
{
    Task<string> ReadAsync(string place, CancellationToken cancellationToken);
}

public enum EmbeddingRole
{
    Document,
    Query,
}

public interface IEmbedder
{
    string Model { get; }

    Task<IReadOnlyList<float[]>> EmbedAsync(
        IReadOnlyList<string> texts,
        EmbeddingRole role,
        CancellationToken cancellationToken);
}

public interface IKnowledgeIndex
{
    Task<bool> UpsertAsync(
        RegistryEntry entry,
        string contentHash,
        IReadOnlyList<string> chunks,
        IReadOnlyList<float[]> embeddings,
        DateTimeOffset fetchedAt,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<IndexedSource>> ListAsync(CancellationToken cancellationToken);
}

public sealed record IndexedSource(string Code, string Kind, int Chunks);

public sealed class EmbeddingNotConfiguredException : Exception
{
    public EmbeddingNotConfiguredException()
        : base("Gömme ayarı eksik.")
    {
    }
}

public sealed class SourceUnavailableException : Exception
{
    public SourceUnavailableException(string message)
        : base(message)
    {
    }
}
