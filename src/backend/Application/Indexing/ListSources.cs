using CarbonIT.Helpdesk.Application.Indexing;

namespace CarbonIT.Helpdesk.Application.Indexing;

public sealed class ListSources
{
    private readonly IKnowledgeIndex _index;

    public ListSources(IKnowledgeIndex index)
    {
        _index = index;
    }

    public Task<IReadOnlyList<IndexedSource>> HandleAsync(CancellationToken cancellationToken)
    {
        return _index.ListAsync(cancellationToken);
    }
}
