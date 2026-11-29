using Microsoft.AspNetCore.Mvc.Testing;

namespace CarbonIT.Helpdesk.Api.Tests;

public sealed class HelpdeskApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public HelpdeskApiFactory(PostgresFixture postgres)
    {
        _connectionString = postgres.ConnectionString;
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Helpdesk", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
    }
}
