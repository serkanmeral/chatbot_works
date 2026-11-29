namespace CarbonIT.Helpdesk.Infrastructure;

public sealed class LlmCredentials
{
    public string ApiKey { get; set; } = "";

    public DateTimeOffset? UpdatedAt { get; set; }
}

public sealed class EmbeddingCredentials
{
    public string ApiKey { get; set; } = "";
}
