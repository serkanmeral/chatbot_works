using System.Net;
using System.Net.Http.Json;
using CarbonIT.Helpdesk.Application.Answering;
using CarbonIT.Helpdesk.Domain.Answering;
using CarbonIT.Helpdesk.Infrastructure;
using CarbonIT.Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CarbonIT.Helpdesk.Api.Tests;

[Collection("postgres")]
public sealed class AdminEndpointTests : IClassFixture<AdminApiFactory>
{
    private readonly AdminApiFactory _factory;

    public AdminEndpointTests(AdminApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Closed_routes_reject_a_visitor_and_a_wrong_password_writes_no_cookie()
    {
        var visitor = _factory.CreateClient();
        var opened = await visitor.PostAsJsonAsync("/api/conversations", SampleVisitor.Card("Ayşe"));
        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);

        var report = await visitor.GetAsync("/api/admin/report?from=2020-01-01&to=2100-01-01");
        Assert.Equal(HttpStatusCode.Unauthorized, report.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsJsonAsync("/api/admin/key", new { value = "gizli" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsync("/api/index", content: null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/sources")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/incentive-card")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsync("/api/incentive-card", content: null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsync("/api/incentive-card/approval", content: null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/admin/reactions?from=2020-01-01&to=2100-01-01")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/api/admin/questions?from=2020-01-01&to=2100-01-01&topic=ürün%20kapsamı&scope=kapsam%20dışı")).StatusCode);

        var wrong = await visitor.PostAsJsonAsync("/api/admin/session", new { password = "yanlis-parola" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.False(wrong.Headers.Contains("Set-Cookie"));
        Assert.DoesNotContain("yanlis-parola", await wrong.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Correct_password_sets_an_http_only_cookie_and_the_body_omits_it()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/admin/session", new { password = AdminSignIn.Password });
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain(AdminSignIn.Password, body);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("helpdesk_admin=", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=28800", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(AdminSignIn.Password, cookie, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Https_forwarding_marks_the_cookie_secure()
    {
        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/admin/session")
        {
            Content = JsonContent.Create(new { password = AdminSignIn.Password }),
        };
        request.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
        var response = await client.SendAsync(request);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Report_counts_two_topics_and_one_out_of_scope_row_inside_the_window()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
            await db.Questions.ExecuteDeleteAsync();
        }

        var visitor = _factory.CreateClient();
        var opened = await visitor.PostAsJsonAsync("/api/conversations", SampleVisitor.Card("Ayşe"));
        var conversation = await opened.Content.ReadFromJsonAsync<ConversationRow>();
        Assert.NotNull(conversation);
        await Ask(visitor, conversation.Id, "ISO nedir?");
        await Ask(visitor, conversation.Id, "Ölçüm nasıl işler?");
        await Ask(visitor, conversation.Id, "Yarın hava nasıl?");

        var client = _factory.CreateClient();
        await AdminSignIn.EnterAsync(client);
        var rows = await client.GetFromJsonAsync<ReportLine[]>("/api/admin/report?from=2020-01-01&to=2100-01-01");
        Assert.NotNull(rows);
        Assert.Equal(14, rows.Length);
        Assert.Equal(1, Count(rows, TopicLabel.Product, AnswerScope.OutOfScope));
        Assert.Equal(1, Count(rows, TopicLabel.Measurement, AnswerScope.OutOfScope));
        Assert.Equal(1, Count(rows, TopicLabel.OutOfScope, AnswerScope.OutOfScope));
        Assert.Equal(3, rows.Sum(row => row.Count));

        var empty = await client.GetFromJsonAsync<ReportLine[]>("/api/admin/report?from=2099-01-01&to=2099-01-02");
        Assert.NotNull(empty);
        Assert.Equal(14, empty.Length);
        Assert.Equal(0, empty.Sum(row => row.Count));
    }

    [Fact]
    public async Task Key_update_stores_the_value_without_returning_it()
    {
        const string key = "test-key-value-9f3a";
        var client = _factory.CreateClient();
        await AdminSignIn.EnterAsync(client);
        var response = await client.PostAsJsonAsync("/api/admin/key", new { value = key });
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"stored\":true", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(key, body);

        Assert.Equal(key, File.ReadAllText(_factory.KeyFile));
        await using var scope = _factory.Services.CreateAsyncScope();
        var credentials = scope.ServiceProvider.GetRequiredService<LlmCredentials>();
        Assert.Equal(key, credentials.ApiKey);
        var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
        var names = await db.AdminActions.Select(action => action.Name).ToListAsync();
        Assert.Contains("anahtar.guncellendi", names);
        Assert.DoesNotContain(names, name => name.Contains(key, StringComparison.Ordinal) || name.Contains(AdminSignIn.Password, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_marked_answer_appears_in_the_period_list()
    {
        var visitor = _factory.CreateClient();
        var opened = await visitor.PostAsJsonAsync("/api/conversations", SampleVisitor.Card("Deniz Kaya"));
        var conversation = await opened.Content.ReadFromJsonAsync<ConversationRow>();
        Assert.NotNull(conversation);
        var asked = await visitor.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/questions",
            new { text = "Tanıtım eksik mi?" });
        var question = await asked.Content.ReadFromJsonAsync<AskedRow>();
        Assert.NotNull(question);
        var marked = await visitor.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/questions/{question.Id}/reaction",
            new { mark = "Beğenilmedi", reason = "Kaynak uymadı" });
        Assert.Equal(HttpStatusCode.OK, marked.StatusCode);

        var client = _factory.CreateClient();
        await AdminSignIn.EnterAsync(client);
        var rows = await client.GetFromJsonAsync<ReactionRow[]>("/api/admin/reactions?from=2020-01-01&to=2100-01-01");
        Assert.NotNull(rows);
        var row = Assert.Single(rows, item => item.Question == "Tanıtım eksik mi?");
        Assert.Equal("Deniz Kaya", row.Name);
        Assert.Equal("Beğenilmedi", row.Mark);
        Assert.Equal("Kaynak uymadı", row.Reason);
        Assert.Equal("kapsam dışı", row.Topic);

        var empty = await client.GetFromJsonAsync<ReactionRow[]>("/api/admin/reactions?from=2099-01-01&to=2099-01-02");
        Assert.NotNull(empty);
        Assert.Empty(empty);
    }

    [Fact]
    public async Task A_topic_count_opens_the_questions_in_that_cell()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
            await db.Questions.ExecuteDeleteAsync();
        }

        var visitor = _factory.CreateClient();
        var opened = await visitor.PostAsJsonAsync("/api/conversations", SampleVisitor.Card("Deniz Kaya"));
        var conversation = await opened.Content.ReadFromJsonAsync<ConversationRow>();
        Assert.NotNull(conversation);
        await Ask(visitor, conversation.Id, "ISO nedir?");

        var client = _factory.CreateClient();
        await AdminSignIn.EnterAsync(client);
        var url = "/api/admin/questions?from=2020-01-01&to=2100-01-01&topic="
            + Uri.EscapeDataString(TopicLabel.Product)
            + "&scope="
            + Uri.EscapeDataString(AnswerScope.OutOfScope);
        var rows = await client.GetFromJsonAsync<QuestionRow[]>(url);
        Assert.NotNull(rows);
        var row = Assert.Single(rows, item => item.Name == "Deniz Kaya" && item.Question == "ISO nedir?");
        Assert.Equal(FixedAnswers.OutOfScope, row.Answer);

        var empty = await client.GetFromJsonAsync<QuestionRow[]>(
            "/api/admin/questions?from=2020-01-01&to=2100-01-01");
        Assert.NotNull(empty);
        Assert.Empty(empty);
    }

    private static int Count(IEnumerable<ReportLine> rows, string topic, string scope)
    {
        return rows.Single(row => row.Topic == topic && row.Scope == scope).Count;
    }

    private static async Task Ask(HttpClient client, Guid conversationId, string text)
    {
        var response = await client.PostAsJsonAsync($"/api/conversations/{conversationId}/questions", new { text });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private sealed record ConversationRow(Guid Id);

    private sealed record AskedRow(Guid Id);

    private sealed record ReactionRow(Guid Id, string Name, string Question, string? Topic, string Mark, string? Reason);

    private sealed record QuestionRow(Guid Id, string Name, string Question, string? Answer);

    private sealed record ReportLine(string Topic, string Scope, int Count);
}

public sealed class AdminApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly string _keyDirectory;

    public AdminApiFactory(PostgresFixture postgres)
    {
        _connectionString = postgres.ConnectionString;
        _keyDirectory = Directory.CreateTempSubdirectory("helpdesk-key").FullName;
        KeyFile = Path.Combine(_keyDirectory, "llm-api-key");
    }

    public string KeyFile { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Helpdesk", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        AdminSignIn.Configure(builder);
        builder.UseSetting("Llm:KeyFile", KeyFile);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IChunkSearch>();
            services.AddSingleton<IChunkSearch, EmptySearch>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_keyDirectory))
        {
            Directory.Delete(_keyDirectory, recursive: true);
        }
    }
}

[Collection("postgres")]
public sealed class AdminLockTests : IClassFixture<AdminLockFactory>
{
    private readonly AdminLockFactory _factory;

    public AdminLockTests(AdminLockFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Five_failures_lock_the_client_for_the_correct_password_too()
    {
        var client = _factory.CreateClient();
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var rejected = await client.PostAsJsonAsync("/api/admin/session", new { password = "yanlis-parola" });
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
            Assert.False(rejected.Headers.Contains("Set-Cookie"));
        }

        var fifth = await client.PostAsJsonAsync("/api/admin/session", new { password = "yanlis-parola" });
        Assert.Equal(HttpStatusCode.TooManyRequests, fifth.StatusCode);
        Assert.False(fifth.Headers.Contains("Set-Cookie"));

        var locked = await client.PostAsJsonAsync("/api/admin/session", new { password = AdminSignIn.Password });
        var body = await locked.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
        Assert.False(locked.Headers.Contains("Set-Cookie"));
        Assert.Contains("15 dakika", body);
        Assert.DoesNotContain(AdminSignIn.Password, body);
    }
}

file sealed class EmptySearch : IChunkSearch
{
    public Task<IReadOnlyList<Passage>> SearchAsync(string question, CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<Passage>>([]);
    }
}

public sealed class AdminLockFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public AdminLockFactory(PostgresFixture postgres)
    {
        _connectionString = postgres.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Helpdesk", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        AdminSignIn.Configure(builder);
    }
}
