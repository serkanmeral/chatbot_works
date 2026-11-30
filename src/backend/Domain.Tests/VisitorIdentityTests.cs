using CarbonIT.Helpdesk.Domain.Visitors;

namespace CarbonIT.Helpdesk.Domain.Tests;

public sealed class VisitorIdentityTests
{
    [Theory]
    [InlineData(null, "Örnek Sanayi", "05320000000", "ornek@firma.test")]
    [InlineData("Ayşe", "  ", "05320000000", "ornek@firma.test")]
    [InlineData("Ayşe", "Örnek Sanayi", "123", "ornek@firma.test")]
    [InlineData("Ayşe", "Örnek Sanayi", "0532abc0000", "ornek@firma.test")]
    [InlineData("Ayşe", "Örnek Sanayi", "05320000000", "ornek")]
    [InlineData("Ayşe", "Örnek Sanayi", "05320000000", "ornek@firma")]
    [InlineData("Ayşe", "Örnek Sanayi", "05320000000", "or nek@firma.test")]
    public void An_incomplete_card_is_rejected(string? name, string? company, string? phone, string? email)
    {
        Assert.Throws<VisitorIdentityRejectedException>(() => VisitorIdentity.Create(name, company, phone, email));
    }

    [Fact]
    public void A_complete_card_is_trimmed_and_the_phone_keeps_its_digits()
    {
        var visitor = VisitorIdentity.Create(
            "  Ayşe Yılmaz  ",
            "  Örnek Sanayi  ",
            "+90 (532) 000-00-00",
            "  ayse@ornek.test  ");

        Assert.Equal("Ayşe Yılmaz", visitor.Name);
        Assert.Equal("Örnek Sanayi", visitor.Company);
        Assert.Equal("+905320000000", visitor.Phone);
        Assert.Equal("ayse@ornek.test", visitor.Email);
    }
}
