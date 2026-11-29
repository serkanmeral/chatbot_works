namespace CarbonIT.Helpdesk.Domain.Answering;

public sealed class AnswerScope
{
    public const string Grounded = "kaynaklı";
    public const string OutOfScope = "kapsam dışı";

    private AnswerScope(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static AnswerScope Create(string? value)
    {
        if (value == Grounded || value == OutOfScope)
        {
            return new AnswerScope(value);
        }

        throw new AnswerScopeException();
    }
}

public sealed class AnswerScopeException : Exception;
