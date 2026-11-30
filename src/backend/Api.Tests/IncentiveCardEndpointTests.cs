using System.Net;
using System.Net.Http.Json;
using CarbonIT.Helpdesk.Domain.Answering;
using CarbonIT.Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarbonIT.Helpdesk.Api.Tests;

[Collection("postgres")]
public sealed class IncentiveCardEndpointTests : IClassFixture<IncentiveCardApiFactory>
{
    private const string Agreed = """
        2023 yılı çağrısı. Destek oranı %60. Üst limit 5.000.000 TL. Son başvuru tarihi 31.12.2023.
        2026-01 çağrısı. Destek oranı %70. Üst limit 7.000.000 TL. Son başvuru tarihi 30.06.2026.
        """;

    private const string Revised = """
        2026-01 çağrısı. Destek oranı %80. Üst limit 8.000.000 TL. Son başvuru tarihi 30.09.2026.
        """;

    private readonly IncentiveCardApiFactory _factory;

    public IncentiveCardEndpointTests(IncentiveCardApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Approval_follows_the_current_summary_and_hides_an_unapproved_rate()
    {
        try
        {
            WriteSources(Agreed);
            var client = _factory.CreateClient();
            await AdminSignIn.EnterAsync(client);
            var drafted = await client.PostAsync("/api/incentive-card", content: null);
            Assert.True(drafted.IsSuccessStatusCode, await drafted.Content.ReadAsStringAsync());
            var hidden = await client.GetFromJsonAsync<CardRow>("/api/incentive-card");
            Assert.NotNull(hidden);
            Assert.False(hidden.Approved);
            Assert.Contains("%70", hidden.Summary);

            await using (var scope = _factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
                var stored = await db.IncentiveCards.SingleAsync();
                Assert.Equal("%70", stored.Rate);
                Assert.False(stored.IsApproved);
            }

            var opened = await client.PostAsJsonAsync("/api/conversations", SampleVisitor.Card("Ayşe"));
            var conversation = await opened.Content.ReadFromJsonAsync<ConversationRow>();
            Assert.NotNull(conversation);
            var before = await Ask(client, conversation.Id);
            Assert.Equal(FixedAnswers.RateWithheld, before.Answer);
            Assert.DoesNotContain("%70", before.Answer);
            Assert.Empty(before.Sources);

            var approved = await client.PostAsync("/api/incentive-card/approval", content: null);
            Assert.True(approved.IsSuccessStatusCode, await approved.Content.ReadAsStringAsync());
            var after = await Ask(client, conversation.Id);
            Assert.Equal(AnswerScope.Grounded, after.Scope);
            Assert.Contains("%70", after.Answer);
            Assert.Contains("7.000.000 TL", after.Answer);
            Assert.Contains(after.Sources, source => source.Code == "kosgeb-yesil-sanayi");
            Assert.Contains(after.Sources, source => source.Code == "cagri-2026-01");

            WriteSources(Revised);
            var redrafted = await client.PostAsync("/api/incentive-card", content: null);
            Assert.True(redrafted.IsSuccessStatusCode, await redrafted.Content.ReadAsStringAsync());
            var stale = await Ask(client, conversation.Id);
            Assert.Equal(FixedAnswers.RateWithheld, stale.Answer);
            Assert.DoesNotContain("%70", stale.Answer);
            Assert.DoesNotContain("%80", stale.Answer);
            Assert.Empty(stale.Sources);
        }
        finally
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
            await db.IncentiveCards.ExecuteDeleteAsync();
        }
    }

    private void WriteSources(string text)
    {
        File.WriteAllText(Path.Combine(_factory.Root, "docs", "program.txt"), text);
        File.WriteAllText(Path.Combine(_factory.Root, "docs", "cagri.txt"), text);
        File.WriteAllText(Path.Combine(_factory.Root, "docs", "tanitim.txt"), "2026 tanıtım. Destek oranı %80. Üst limit 9.000.000 TL.");
    }

    private static async Task<QuestionRow> Ask(HttpClient client, Guid conversationId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/conversations/{conversationId}/questions",
            new { text = "Destek oranı yüzde kaç?" });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, body);
        var question = await response.Content.ReadFromJsonAsync<QuestionRow>();
        Assert.NotNull(question);
        return question;
    }

    private sealed record CardRow(bool Approved, string? Summary);

    private sealed record ConversationRow(Guid Id);

    private sealed record QuestionRow(string? Scope, string? Answer, SourceRow[] Sources);

    private sealed record SourceRow(string Code, string Title);
}

public sealed class IncentiveCardApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public IncentiveCardApiFactory(PostgresFixture postgres)
    {
        _connectionString = postgres.ConnectionString;
        Root = Directory.CreateTempSubdirectory("helpdesk-card").FullName;
        Directory.CreateDirectory(Path.Combine(Root, "docs"));
        File.WriteAllText(
            Path.Combine(Root, "resources.md"),
            """
            | Kod | Tür | Yer | Cevapta neyi söyler |
            | --- | --- | --- | --- |
            | `tanitim` | Eğitim anlatımı | `docs/tanitim.txt` | tanıtım |
            | `cagri-2026-01` | Çağrı | `docs/cagri.txt` | çağrı |
            | `kosgeb-yesil-sanayi` | Resmi program | `docs/program.txt` | program |
            | `ankarabt` | Kurum kimliği | `docs/kurum.txt` | kurum |
            """);
        File.WriteAllText(Path.Combine(Root, "docs", "kurum.txt"), "2026 kurum. Destek oranı %80.");
    }

    public string Root { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Helpdesk", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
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
