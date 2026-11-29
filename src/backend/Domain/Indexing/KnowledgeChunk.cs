namespace CarbonIT.Helpdesk.Domain.Indexing;

public sealed class KnowledgeChunk
{
    private KnowledgeChunk()
    {
        Body = "";
        Embedding = [];
    }

    public Guid Id { get; private set; }

    public Guid SourceId { get; private set; }

    public int Position { get; private set; }

    public string Body { get; private set; }

    public float[] Embedding { get; private set; }

    public static KnowledgeChunk Create(Guid sourceId, int position, string body, float[] embedding)
    {
        return new KnowledgeChunk
        {
            Id = Guid.NewGuid(),
            SourceId = sourceId,
            Position = position,
            Body = body,
            Embedding = embedding,
        };
    }
}
