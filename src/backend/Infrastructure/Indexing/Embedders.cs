using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CarbonIT.Helpdesk.Application.Indexing;
using Microsoft.Extensions.Options;

namespace CarbonIT.Helpdesk.Infrastructure.Indexing;

public sealed class LiveEmbedder : IEmbedder
{
    private readonly HttpClient _http;
    private readonly LlmOptions _options;
    private readonly EmbeddingCredentials _credentials;

    public LiveEmbedder(HttpClient http, IOptions<LlmOptions> options, EmbeddingCredentials credentials)
    {
        _http = http;
        _options = options.Value;
        _credentials = credentials;
    }

    public string Model => _options.EmbeddingModel;

    public async Task<IReadOnlyList<float[]>> EmbedAsync(
        IReadOnlyList<string> texts,
        EmbeddingRole role,
        CancellationToken cancellationToken)
    {
        if (texts.Count == 0)
        {
            return [];
        }

        if (string.IsNullOrWhiteSpace(_credentials.ApiKey)
            || string.IsNullOrWhiteSpace(_options.EmbeddingBaseUrl)
            || string.IsNullOrWhiteSpace(_options.EmbeddingModel))
        {
            throw new EmbeddingNotConfiguredException();
        }

        var inputType = role == EmbeddingRole.Query ? "query" : "document";
        var vectors = new List<float[]>(texts.Count);
        for (var offset = 0; offset < texts.Count; offset += 32)
        {
            var batch = texts.Skip(offset).Take(32).ToArray();
            using var response = await PostBatchAsync(batch, inputType, cancellationToken);
            var body = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(cancellationToken);
            if (body?.Data is null || body.Data.Length != batch.Length)
            {
                throw new InvalidOperationException("Gömme yanıtı eksik.");
            }

            foreach (var item in body.Data.OrderBy(item => item.Index))
            {
                vectors.Add(item.Embedding);
            }
        }

        return vectors;
    }

    private async Task<HttpResponseMessage> PostBatchAsync(
        string[] batch,
        string inputType,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, EmbeddingsUri(_options.EmbeddingBaseUrl));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _credentials.ApiKey);
            request.Content = JsonContent.Create(new EmbeddingRequest(_options.EmbeddingModel, batch, inputType));
            var response = await _http.SendAsync(request, cancellationToken);
            if (response.StatusCode != HttpStatusCode.TooManyRequests || attempt >= 4)
            {
                response.EnsureSuccessStatusCode();
                return response;
            }

            var wait = RetryDelay(response);
            response.Dispose();
            await Task.Delay(wait, cancellationToken);
        }
    }

    private static TimeSpan RetryDelay(HttpResponseMessage response)
    {
        var delay = response.Headers.RetryAfter?.Delta
            ?? (response.Headers.RetryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : (TimeSpan?)null)
            ?? TimeSpan.FromSeconds(21);
        if (delay < TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        return delay > TimeSpan.FromMinutes(2) ? TimeSpan.FromMinutes(2) : delay;
    }

    private static Uri EmbeddingsUri(string baseUrl)
    {
        var trimmed = baseUrl.TrimEnd('/');
        return new Uri($"{trimmed}/embeddings");
    }

    private sealed record EmbeddingRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("input")] string[] Input,
        [property: JsonPropertyName("input_type")] string InputType);

    private sealed record EmbeddingResponse(
        [property: JsonPropertyName("data")] EmbeddingItem[] Data);

    private sealed record EmbeddingItem(
        [property: JsonPropertyName("index")] int Index,
        [property: JsonPropertyName("embedding")] float[] Embedding);
}

public sealed class FakeEmbedder : IEmbedder
{
    public string Model => "fake";

    public Task<IReadOnlyList<float[]>> EmbedAsync(
        IReadOnlyList<string> texts,
        EmbeddingRole role,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<float[]> vectors = texts
            .Select(text =>
            {
                var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text));
                return new[] { hash[0] / 255f, hash[1] / 255f, hash[2] / 255f };
            })
            .ToArray();
        return Task.FromResult(vectors);
    }
}
