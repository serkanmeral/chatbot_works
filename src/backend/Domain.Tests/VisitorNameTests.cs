using CarbonIT.Helpdesk.Domain.Visitors;

namespace CarbonIT.Helpdesk.Domain.Tests;

public sealed class VisitorNameTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_name_is_rejected(string? raw)
    {
        Assert.Throws<VisitorNameRequiredException>(() => VisitorName.Create(raw));
    }

    [Fact]
    public void Name_is_trimmed()
    {
        var name = VisitorName.Create("  Ayşe  ");

        Assert.Equal("Ayşe", name.Value);
    }
}
