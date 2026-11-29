using System.Net;
using System.Text;
using CarbonIT.Helpdesk.Application.Indexing;
using CarbonIT.Helpdesk.Infrastructure;
using CarbonIT.Helpdesk.Infrastructure.Indexing;
using Microsoft.Extensions.Options;

namespace CarbonIT.Helpdesk.Api.Tests;

public sealed class EmbeddingClientTests
{
    [Fact]
    public async Task Empty_embedding_key_does_not_call_the_provider()
    {
        var handler = new RecordingHandler();
        var embedder = Create(handler, apiKey: "");

        await Assert.ThrowsAsync<EmbeddingNotConfiguredException>(() =>
            embedder.EmbedAsync(["CarbonIT"], EmbeddingRole.Document, CancellationToken.None));

        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task Document_and_query_use_the_embedding_endpoint()
    {
        var handler = new RecordingHandler();
        var embedder = Create(handler, apiKey: "test-embedding-key");

        var documents = await embedder.EmbedAsync(["parça"], EmbeddingRole.Document, CancellationToken.None);
        var queries = await embedder.EmbedAsync(["soru"], EmbeddingRole.Query, CancellationToken.None);

        Assert.Equal([0.25f, 0.5f], documents[0]);
        Assert.Equal([0.25f, 0.5f], queries[0]);
        Assert.Equal(2, handler.Calls);
        Assert.Equal("https://api.voyageai.com/v1/embeddings", handler.Urls[0]);
        Assert.Equal("https://api.voyageai.com/v1/embeddings", handler.Urls[1]);
        Assert.Contains("\"input_type\":\"document\"", handler.Bodies[0], StringComparison.Ordinal);
        Assert.Contains("\"input_type\":\"query\"", handler.Bodies[1], StringComparison.Ordinal);
        Assert.Contains("\"model\":\"voyage-4\"", handler.Bodies[0], StringComparison.Ordinal);
        Assert.All(handler.Authorizations, value => Assert.Equal("Bearer test-embedding-key", value));
    }

    [Fact]
    public async Task A_rate_limit_is_retried_and_then_the_vector_is_kept()
    {
        var handler = new RecordingHandler { RateLimitOnce = true };
        var embedder = Create(handler, apiKey: "test-embedding-key");

        var vectors = await embedder.EmbedAsync(["parça"], EmbeddingRole.Document, CancellationToken.None);

        Assert.Equal([0.25f, 0.5f], vectors[0]);
        Assert.Equal(2, handler.Calls);
    }

    private static LiveEmbedder Create(RecordingHandler handler, string apiKey)
    {
        var options = Options.Create(new LlmOptions
        {
            ApiKey = "chat-key",
            BaseUrl = "https://api.anthropic.com/v1",
            ChatModel = "claude-sonnet-5-5",
            EmbeddingBaseUrl = "https://api.voyageai.com/v1",
            EmbeddingModel = "voyage-4",
        });
        return new LiveEmbedder(new HttpClient(handler), options, new EmbeddingCredentials { ApiKey = apiKey });
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        public List<string> Urls { get; } = [];

        public List<string> Bodies { get; } = [];

        public List<string> Authorizations { get; } = [];

        public bool RateLimitOnce { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;
            Urls.Add(request.RequestUri!.ToString());
            Authorizations.Add(request.Headers.Authorization?.ToString() ?? "");
            Bodies.Add(request.Content is null
                ? ""
                : await request.Content.ReadAsStringAsync(cancellationToken));
            if (RateLimitOnce && Calls == 1)
            {
                var limited = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
                limited.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.Zero);
                return limited;
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"data":[{"index":0,"embedding":[0.25,0.5]}]}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        }
    }
}
