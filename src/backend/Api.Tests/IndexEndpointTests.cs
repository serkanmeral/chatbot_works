using System.Net;
using System.Net.Http.Json;
using CarbonIT.Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarbonIT.Helpdesk.Api.Tests;

[Collection("postgres")]
public sealed class IndexEndpointTests : IClassFixture<IndexApiFactory>
{
    private readonly IndexApiFactory _factory;

    public IndexEndpointTests(IndexApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Registry_indexes_the_listed_file_once_and_keeps_its_kind()
    {
        var client = _factory.CreateClient();
        await AdminSignIn.EnterAsync(client);

        var first = await client.PostAsync("/api/index", content: null);
        var firstBody = await first.Content.ReadAsStringAsync();
        Assert.True(first.StatusCode == HttpStatusCode.OK, firstBody);

        var again = await client.PostAsync("/api/index", content: null);
        var againBody = await again.Content.ReadAsStringAsync();
        Assert.True(again.StatusCode == HttpStatusCode.OK, againBody);

        var sources = await client.GetFromJsonAsync<SourceRow[]>("/api/sources");
        var source = Assert.Single(sources!);
        Assert.Equal("ornek", source.Code);
        Assert.Equal("urun", source.Kind);
        Assert.Equal(1, source.Chunks);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
        var stored = await db.KnowledgeSources.SingleAsync(item => item.Code == "ornek");
        var chunks = await db.KnowledgeChunks.CountAsync(item => item.SourceId == stored.Id);
        Assert.Equal("urun", stored.Kind);
        Assert.Equal(1, chunks);
        Assert.False(await db.KnowledgeSources.AnyAsync(item => item.Code == "gizli"));
    }

    private sealed record SourceRow(string Code, string Kind, int Chunks);
}

public sealed class IndexApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public IndexApiFactory(PostgresFixture postgres)
    {
        _connectionString = postgres.ConnectionString;
        Root = Directory.CreateTempSubdirectory("helpdesk-sources").FullName;
        Directory.CreateDirectory(Path.Combine(Root, "docs"));
        File.WriteAllText(Path.Combine(Root, "docs", "ornek.txt"), "abcdefghij");
        File.WriteAllText(Path.Combine(Root, "docs", "gizli.txt"), "bu dosya kayitta yok");
        File.WriteAllText(
            Path.Combine(Root, "resources.md"),
            """
            | Kod | Tür | Yer | Cevapta neyi söyler |
            | --- | --- | --- | --- |
            | `ornek` | Ürün | `docs/ornek.txt` | deneme |
            """);
    }

    public string Root { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Helpdesk", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Embeddings:Mode", "fake");
        builder.UseSetting("Sources:Root", Root);
        builder.UseSetting("Sources:Registry", Path.Combine(Root, "resources.md"));
        AdminSignIn.Configure(builder);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }
}
