using System.Net;
using System.Net.Http.Json;
using CarbonIT.Helpdesk.Application.Answering;
using CarbonIT.Helpdesk.Application.Incentives;
using CarbonIT.Helpdesk.Domain.Answering;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CarbonIT.Helpdesk.Api.Tests;

[Collection("postgres")]
public sealed class AnswerEndpointTests : IClassFixture<AnswerApiFactory>
{
    private readonly AnswerApiFactory _factory;

    public AnswerEndpointTests(AnswerApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Indexed_text_is_quoted_with_its_source_and_a_miss_stays_fixed()
    {
        var client = _factory.CreateClient();
        await AdminSignIn.EnterAsync(client);
        var indexed = await client.PostAsync("/api/index", content: null);
        Assert.True(indexed.IsSuccessStatusCode, await indexed.Content.ReadAsStringAsync());

        var opened = await client.PostAsJsonAsync("/api/conversations", SampleVisitor.Card("Ayşe"));
        var conversation = await opened.Content.ReadFromJsonAsync<ConversationRow>();
        Assert.NotNull(conversation);

        var grounded = await Ask(client, conversation.Id, "ISO 14064 nedir?");
        Assert.Equal(AnswerScope.Grounded, grounded.Scope);
        Assert.Equal(TopicLabel.Product, grounded.Topic);
        Assert.Contains("ISO 14064 ve ISO 14067 kapsamindadir.", grounded.Answer);
        Assert.Equal("carbonit", Assert.Single(grounded.Sources).Code);
        Assert.Equal("CarbonIT", grounded.Sources[0].Title);

        var missed = await Ask(client, conversation.Id, "Bugün hava nasıl?");
        Assert.Equal(AnswerScope.OutOfScope, missed.Scope);
        Assert.Equal(TopicLabel.OutOfScope, missed.Topic);
        Assert.Equal(FixedAnswers.OutOfScope, missed.Answer);
        Assert.Empty(missed.Sources);

        var rate = await Ask(client, conversation.Id, "Destek oranı yüzde kaç?");
        Assert.Equal(TopicLabel.Rate, rate.Topic);
        Assert.Equal(FixedAnswers.RateWithheld, rate.Answer);
        Assert.Empty(rate.Sources);
    }

    private static async Task<QuestionRow> Ask(HttpClient client, Guid conversationId, string text)
    {
        var response = await client.PostAsJsonAsync($"/api/conversations/{conversationId}/questions", new { text });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, body);
        var question = await response.Content.ReadFromJsonAsync<QuestionRow>();
        Assert.NotNull(question);
        return question;
    }

    private sealed record ConversationRow(Guid Id, string Name);

    private sealed record QuestionRow(string? Topic, string? Scope, string? Answer, SourceRow[] Sources);

    private sealed record SourceRow(string Code, string Title);
}

public sealed class AnswerApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public AnswerApiFactory(PostgresFixture postgres)
    {
        _connectionString = postgres.ConnectionString;
        Root = Directory.CreateTempSubdirectory("helpdesk-answers").FullName;
        Directory.CreateDirectory(Path.Combine(Root, "docs"));
        File.WriteAllText(Path.Combine(Root, "docs", "urun.txt"), "ISO 14064 ve ISO 14067 kapsamindadir. Hava raporu.");
        File.WriteAllText(
            Path.Combine(Root, "resources.md"),
            """
            | Kod | Tür | Yer | Cevapta neyi söyler |
            | --- | --- | --- | --- |
            | `carbonit` | Ürün | `docs/urun.txt` | deneme |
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

[Collection("postgres")]
public sealed class GoldenQuestionTests : IClassFixture<GoldenApiFactory>
{
    private readonly GoldenApiFactory _factory;

    public GoldenQuestionTests(GoldenApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Golden_list_passes_against_the_scripted_search()
    {
        var client = _factory.CreateClient();
        var opened = await client.PostAsJsonAsync("/api/conversations", SampleVisitor.Card("Ayşe"));
        var conversation = await opened.Content.ReadFromJsonAsync<ConversationRow>();
        Assert.NotNull(conversation);

        foreach (var row in GoldenList.Read(FindQuestionsFile()))
        {
            var response = await client.PostAsJsonAsync(
                $"/api/conversations/{conversation.Id}/questions",
                new { text = row.Question });
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Created, body);
            var question = await response.Content.ReadFromJsonAsync<QuestionRow>();
            Assert.NotNull(question);
            Assert.Equal(row.Scope, question.Scope);
            Assert.Equal(row.Topic, question.Topic);
            if (row.Topic == TopicLabel.Rate)
            {
                Assert.Equal("Destek oranı %70.", question.Answer);
                Assert.DoesNotContain(row.Passage, question.Answer);
                Assert.Contains(question.Sources, source => source.Code == IncentiveSourceCodes.Program);
                Assert.Contains(question.Sources, source => source.Code == IncentiveSourceCodes.Call);
            }
            else if (row.Scope == AnswerScope.Grounded)
            {
                Assert.Contains(row.Passage, question.Answer);
                Assert.Equal(row.Source, Assert.Single(question.Sources).Code);
            }
            else
            {
                Assert.Equal(FixedAnswers.OutOfScope, question.Answer);
                Assert.Empty(question.Sources);
            }
        }
    }

    private static string FindQuestionsFile()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "docs", "eval", "questions.md");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("Altın soru dosyası bulunamadı.");
    }

    private sealed record ConversationRow(Guid Id);

    private sealed record QuestionRow(string? Topic, string? Scope, string? Answer, SourceRow[] Sources);

    private sealed record SourceRow(string Code, string Title);
}

public sealed class GoldenApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly IReadOnlyList<GoldenRow> _rows;

    public GoldenApiFactory(PostgresFixture postgres)
    {
        _connectionString = postgres.ConnectionString;
        _rows = GoldenList.Read(FindQuestionsFile());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Helpdesk", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IChunkSearch>();
            services.AddSingleton<IChunkSearch>(new ScriptedSearch(_rows));
            services.RemoveAll<IApprovedIncentiveCard>();
            services.AddSingleton<IApprovedIncentiveCard>(new GoldenCard("Destek oranı %70."));
        });
    }

    private static string FindQuestionsFile()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "docs", "eval", "questions.md");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("Altın soru dosyası bulunamadı.");
    }
}

public sealed record GoldenRow(string Question, string Scope, string Topic, string Source, string Passage);

public static class GoldenList
{
    public static IReadOnlyList<GoldenRow> Read(string path)
    {
        var rows = new List<GoldenRow>();
        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (!line.StartsWith('|') || line.Contains("---", StringComparison.Ordinal))
            {
                continue;
            }

            var cells = line.Split('|', StringSplitOptions.TrimEntries);
            if (cells.Length < 6 || cells[1] == "Soru")
            {
                continue;
            }

            rows.Add(new GoldenRow(cells[1], cells[2], cells[3], cells[4], cells[5]));
        }

        return rows;
    }
}

public sealed class GoldenCard : IApprovedIncentiveCard
{
    private readonly ApprovedIncentiveCard _card;

    public GoldenCard(string summary)
    {
        _card = new ApprovedIncentiveCard(summary);
    }

    public Task<ApprovedIncentiveCard?> GetAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<ApprovedIncentiveCard?>(_card);
    }
}

public sealed class ScriptedSearch : IChunkSearch
{
    private readonly Dictionary<string, Passage[]> _passages;

    public ScriptedSearch(IEnumerable<GoldenRow> rows)
    {
        _passages = rows.ToDictionary(
            row => row.Question,
            row => string.IsNullOrWhiteSpace(row.Passage)
                ? []
                : new[] { new Passage(row.Source, row.Passage) },
            StringComparer.Ordinal);
    }

    public Task<IReadOnlyList<Passage>> SearchAsync(string question, CancellationToken cancellationToken)
    {
        IReadOnlyList<Passage> passages = _passages.TryGetValue(question, out var found) ? found : [];
        return Task.FromResult(passages);
    }
}
