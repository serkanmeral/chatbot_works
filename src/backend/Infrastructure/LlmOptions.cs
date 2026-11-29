namespace CarbonIT.Helpdesk.Infrastructure;

public sealed class LlmOptions
{
    public string ApiKey { get; set; } = "";

    public string BaseUrl { get; set; } = "";

    public string ChatModel { get; set; } = "";

    public string EmbeddingBaseUrl { get; set; } = "";

    public string EmbeddingModel { get; set; } = "";
}
