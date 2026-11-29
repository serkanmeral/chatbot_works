namespace CarbonIT.Helpdesk.Domain.Conversations;

public sealed class Conversation
{
    private readonly List<Question> _questions = [];

    private Conversation()
    {
        VisitorName = "";
    }

    public Guid Id { get; private set; }

    public string VisitorName { get; private set; }

    public DateTimeOffset OpenedAt { get; private set; }

    public IReadOnlyList<Question> Questions => _questions;

    public static Conversation Open(string? name, DateTimeOffset openedAt)
    {
        var visitor = Visitors.VisitorName.Create(name);
        return new Conversation
        {
            Id = Guid.NewGuid(),
            VisitorName = visitor.Value,
            OpenedAt = openedAt,
        };
    }

    public Question Ask(string? text, DateTimeOffset askedAt)
    {
        var body = QuestionText.Create(text);
        var question = Question.Create(Id, body.Value, askedAt);
        _questions.Add(question);
        return question;
    }
}
