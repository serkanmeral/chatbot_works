namespace CarbonIT.Helpdesk.Domain.Conversations;

public sealed class Conversation
{
    private readonly List<Question> _questions = [];

    private Conversation()
    {
        VisitorName = "";
        Company = "";
        Phone = "";
        Email = "";
    }

    public Guid Id { get; private set; }

    public string VisitorName { get; private set; }

    public string Company { get; private set; }

    public string Phone { get; private set; }

    public string Email { get; private set; }

    public DateTimeOffset OpenedAt { get; private set; }

    public IReadOnlyList<Question> Questions => _questions;

    public static Conversation Open(string? name, string? company, string? phone, string? email, DateTimeOffset openedAt)
    {
        var visitor = Visitors.VisitorIdentity.Create(name, company, phone, email);
        return new Conversation
        {
            Id = Guid.NewGuid(),
            VisitorName = visitor.Name,
            Company = visitor.Company,
            Phone = visitor.Phone,
            Email = visitor.Email,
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
