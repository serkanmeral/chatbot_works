using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CarbonIT.Helpdesk.Application.Answering;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CarbonIT.Helpdesk.Infrastructure.Answering;

public sealed class LiveAnswerComposer : IAnswerComposer
{
    private readonly HttpClient _http;
    private readonly LlmOptions _options;
    private readonly LlmCredentials _credentials;
    private readonly ILogger<LiveAnswerComposer> _logger;

    public LiveAnswerComposer(HttpClient http, IOptions<LlmOptions> options, LlmCredentials credentials, ILogger<LiveAnswerComposer> logger)
    {
        _http = http;
        _options = options.Value;
        _credentials = credentials;
        _logger = logger;
    }

    public async Task<string> ComposeAsync(string question, IReadOnlyList<Passage> passages, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_credentials.ApiKey)
            || string.IsNullOrWhiteSpace(_options.BaseUrl)
            || string.IsNullOrWhiteSpace(_options.ChatModel))
        {
            throw new AnswerGenerationException();
        }

        var passagesText = string.Join(
            "\n\n",
            passages.Select(passage => $"Kaynak {passage.SourceCode}:\n{passage.Body}"));
        using var request = new HttpRequestMessage(HttpMethod.Post, ChatUri(_options.BaseUrl));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _credentials.ApiKey);
        request.Content = JsonContent.Create(new ChatRequest(
            _options.ChatModel,
            4096,
            [
                new ChatMessage("system", "Yalnızca verilen parçalardaki bilgiyle Türkçe cevap ver. Cevabı cümle sonunda bitir, kelimeyi yarıda kesme. Parçada olmayan oranı, limiti, tarihi, fiyatı ve uygunluk hükmünü yazma. Destek oranı, üst limit ve takvim tarihi parçadan silinmişse bu sayıları tahmin etme."),
                new ChatMessage("user", $"Soru: {question}\n\nParçalar:\n{passagesText}"),
            ]));

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Sohbet isteği başarısız oldu. Durum: {Status}", (int)response.StatusCode);
                throw new AnswerGenerationException();
            }

            var body = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
            var text = body?.Choices?.FirstOrDefault()?.Message?.Content?.Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                _logger.LogWarning("Sohbet yanıtı boş döndü.");
                throw new AnswerGenerationException();
            }

            return text;
        }
        catch (AnswerGenerationException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Sohbet isteği tamamlanamadı. Tür: {Type}", exception.GetType().Name);
            throw new AnswerGenerationException();
        }
    }

    private static Uri ChatUri(string baseUrl)
    {
        return new Uri($"{baseUrl.TrimEnd('/')}/chat/completions");
    }

    private sealed record ChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("max_tokens")] int MaxTokens,
        [property: JsonPropertyName("messages")] ChatMessage[] Messages);

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record ChatResponse(
        [property: JsonPropertyName("choices")] ChatChoice[]? Choices);

    private sealed record ChatChoice(
        [property: JsonPropertyName("message")] ChatMessageBody? Message);

    private sealed record ChatMessageBody(
        [property: JsonPropertyName("content")] string? Content);
}
