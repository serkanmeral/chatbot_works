namespace CarbonIT.Helpdesk.Domain.Answering;

public sealed class TopicLabel
{
    public const string Product = "ürün kapsamı";
    public const string Measurement = "ölçüm süreci";
    public const string Conditions = "teşvik koşulları";
    public const string Rate = "destek oranı ve limit";
    public const string ApplicationSteps = "başvuru adımları";
    public const string OutOfScope = "kapsam dışı";
    public const string Other = "diğer";

    private static readonly string[] Allowed =
    [
        Product,
        Measurement,
        Conditions,
        Rate,
        ApplicationSteps,
        OutOfScope,
        Other,
    ];

    private TopicLabel(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static TopicLabel Create(string? value)
    {
        var match = Allowed.FirstOrDefault(label => label == value);
        if (match is null)
        {
            throw new TopicLabelException();
        }

        return new TopicLabel(match);
    }
}

public sealed class TopicLabelException : Exception;
