using CarbonIT.Helpdesk.Domain.Indexing;

namespace CarbonIT.Helpdesk.Domain.Tests;

public sealed class TextChunkerTests
{
    [Fact]
    public void Short_text_splits_into_the_expected_pieces()
    {
        var chunks = TextChunker.Split("abcdefghij", 4);

        Assert.Equal(["abcd", "efgh", "ij"], chunks);
    }
}
