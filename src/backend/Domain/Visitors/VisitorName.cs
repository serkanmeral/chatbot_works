namespace CarbonIT.Helpdesk.Domain.Visitors;

public sealed record VisitorName
{
    public string Value { get; }

    private VisitorName(string value)
    {
        Value = value;
    }

    public static VisitorName Create(string? raw)
    {
        var trimmed = raw?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            throw new VisitorNameRequiredException();
        }

        return new VisitorName(trimmed);
    }
}

public sealed class VisitorNameRequiredException : Exception;
