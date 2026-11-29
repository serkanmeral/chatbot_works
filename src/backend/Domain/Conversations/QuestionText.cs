namespace CarbonIT.Helpdesk.Domain.Conversations;

public sealed record QuestionText
{
    public string Value { get; }

    private QuestionText(string value)
    {
        Value = value;
    }

    public static QuestionText Create(string? raw)
    {
        var trimmed = raw?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            throw new QuestionTextRequiredException();
        }

        return new QuestionText(trimmed);
    }
}

public sealed class QuestionTextRequiredException : Exception;
