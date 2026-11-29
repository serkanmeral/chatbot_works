using CarbonIT.Helpdesk.Domain.Answering;

namespace CarbonIT.Helpdesk.Domain.Conversations;

public sealed class Question
{
    private Question()
    {
        Text = "";
    }

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    public string Text { get; private set; }

    public DateTimeOffset AskedAt { get; private set; }

    public string? Topic { get; private set; }

    public string? Scope { get; private set; }

    public string? Answer { get; private set; }

    public string? Sources { get; private set; }

    public string? Mark { get; private set; }

    public string? Reason { get; private set; }

    internal static Question Create(Guid conversationId, string text, DateTimeOffset askedAt)
    {
        return new Question
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            Text = text,
            AskedAt = askedAt,
        };
    }

    public void Close(string scope, string topic, string answer, IReadOnlyList<string> sourceCodes)
    {
        Scope = AnswerScope.Create(scope).Value;
        Topic = TopicLabel.Create(topic).Value;
        Answer = answer;
        Sources = string.Join(',', sourceCodes.Distinct(StringComparer.Ordinal));
    }

    public void Rate(string? mark, string? reason)
    {
        if (string.IsNullOrWhiteSpace(Answer))
        {
            throw new AnswerMarkRejectedException();
        }

        var chosen = AnswerMark.Parse(mark, reason);
        Mark = chosen.Mark;
        Reason = chosen.Reason;
    }
}
