namespace CarbonIT.Helpdesk.Api.Tests;

internal static class SampleVisitor
{
    public static object Card(string name)
    {
        return new
        {
            name,
            company = "Örnek Sanayi",
            phone = "05320000000",
            email = "ornek@firma.test",
        };
    }
}
