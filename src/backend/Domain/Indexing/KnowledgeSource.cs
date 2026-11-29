namespace CarbonIT.Helpdesk.Domain.Indexing;

public sealed class KnowledgeSource
{
    private KnowledgeSource()
    {
        Code = "";
        Kind = "";
        Location = "";
        ContentHash = "";
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; }

    public string Kind { get; private set; }

    public string Location { get; private set; }

    public string ContentHash { get; private set; }

    public DateTimeOffset FetchedAt { get; private set; }

    public static KnowledgeSource Create(
        string code,
        string kind,
        string location,
        string contentHash,
        DateTimeOffset fetchedAt)
    {
        return new KnowledgeSource
        {
            Id = Guid.NewGuid(),
            Code = code,
            Kind = kind,
            Location = location,
            ContentHash = contentHash,
            FetchedAt = fetchedAt,
        };
    }

    public void NoteFetch(string location, string contentHash, DateTimeOffset fetchedAt)
    {
        Location = location;
        ContentHash = contentHash;
        FetchedAt = fetchedAt;
    }
}
