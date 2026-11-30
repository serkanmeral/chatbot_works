using System.Net;
using System.Net.Http.Json;
using CarbonIT.Helpdesk.Domain.Answering;
using CarbonIT.Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarbonIT.Helpdesk.Api.Tests;

[Collection("postgres")]
public sealed class ConversationEndpointTests : IClassFixture<HelpdeskApiFactory>
{
    private readonly HelpdeskApiFactory _factory;

    public ConversationEndpointTests(HelpdeskApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Blank_name_does_not_create_a_conversation(string? name)
    {
        var before = await CountConversationsAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/conversations", new { name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(before, await CountConversationsAsync());
    }

    [Fact]
    public async Task Accepted_name_stores_the_question_with_that_name()
    {
        var client = _factory.CreateClient();

        var opened = await client.PostAsJsonAsync(
            "/api/conversations",
            new { name = "  Ayşe Yılmaz  ", company = " Örnek Sanayi ", phone = "+90 (532) 000-00-00", email = " ayse@ornek.test " });
        var openedBody = await opened.Content.ReadAsStringAsync();
        Assert.True(opened.StatusCode == HttpStatusCode.Created, openedBody);
        var conversation = await opened.Content.ReadFromJsonAsync<ConversationBody>();
        Assert.NotNull(conversation);
        Assert.Equal("Ayşe Yılmaz", conversation.Name);
        Assert.Equal("Örnek Sanayi", conversation.Company);
        Assert.Equal("+905320000000", conversation.Phone);
        Assert.Equal("ayse@ornek.test", conversation.Email);

        var asked = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/questions",
            new { text = "  Teşvik kimlere açık?  " });
        var askedBody = await asked.Content.ReadAsStringAsync();
        Assert.True(asked.StatusCode == HttpStatusCode.Created, askedBody);
        var question = await asked.Content.ReadFromJsonAsync<QuestionBody>();
        Assert.NotNull(question);
        Assert.Equal("Ayşe Yılmaz", question.Name);
        Assert.Equal("Teşvik kimlere açık?", question.Text);
        Assert.Equal("teşvik koşulları", question.Topic);
        Assert.Equal("kapsam dışı", question.Scope);
        Assert.Equal(FixedAnswers.OutOfScope, question.Answer);
        Assert.Empty(question.Sources);

        var loaded = await client.GetFromJsonAsync<ConversationBody>($"/api/conversations/{conversation.Id}");
        Assert.NotNull(loaded);
        Assert.Single(loaded.Questions);
        Assert.Equal(question.Text, loaded.Questions[0].Text);
        Assert.Equal(question.Name, loaded.Questions[0].Name);
        Assert.Equal(question.Answer, loaded.Questions[0].Answer);
    }

    [Fact]
    public async Task A_visitor_can_change_a_dislike_into_a_like()
    {
        var client = _factory.CreateClient();
        var opened = await client.PostAsJsonAsync("/api/conversations", SampleVisitor.Card("Deniz Kaya"));
        var conversation = await opened.Content.ReadFromJsonAsync<ConversationBody>();
        Assert.NotNull(conversation);
        var asked = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/questions",
            new { text = "Bugün hava nasıl?" });
        var question = await asked.Content.ReadFromJsonAsync<QuestionBody>();
        Assert.NotNull(question);

        var missing = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/questions/{question.Id}/reaction",
            new { mark = "Beğenilmedi", reason = "" });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);

        var disliked = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/questions/{question.Id}/reaction",
            new { mark = "Beğenilmedi", reason = "Eksik kaldı" });
        Assert.Equal(HttpStatusCode.OK, disliked.StatusCode);

        var liked = await client.PostAsJsonAsync(
            $"/api/conversations/{conversation.Id}/questions/{question.Id}/reaction",
            new { mark = "Beğenildi" });
        var likedBody = await liked.Content.ReadFromJsonAsync<ReactionBody>();
        Assert.Equal(HttpStatusCode.OK, liked.StatusCode);
        Assert.NotNull(likedBody);
        Assert.Equal("Beğenildi", likedBody.Mark);
        Assert.Null(likedBody.Reason);

        var stranger = await client.PostAsJsonAsync(
            $"/api/conversations/{Guid.NewGuid()}/questions/{question.Id}/reaction",
            new { mark = "Beğenildi" });
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);

        var loaded = await client.GetFromJsonAsync<ConversationBody>($"/api/conversations/{conversation.Id}");
        Assert.NotNull(loaded);
        Assert.Equal("Beğenildi", loaded.Questions[0].Mark);
        Assert.Null(loaded.Questions[0].Reason);
    }

    private async Task<int> CountConversationsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
        return await db.Conversations.CountAsync();
    }

    private sealed record ConversationBody(
        Guid Id,
        string Name,
        string Company,
        string Phone,
        string Email,
        DateTimeOffset OpenedAt,
        QuestionBody[] Questions);

    private sealed record QuestionBody(
        Guid Id,
        string Name,
        string Text,
        DateTimeOffset AskedAt,
        string? Topic,
        string? Scope,
        string? Answer,
        SourceBody[] Sources,
        string? Mark,
        string? Reason);

    private sealed record ReactionBody(Guid Id, string Mark, string? Reason);

    private sealed record SourceBody(string Code, string Title);
}
