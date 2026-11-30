using CarbonIT.Helpdesk.Application.Answering;
using CarbonIT.Helpdesk.Domain.Conversations;
using CarbonIT.Helpdesk.Domain.Visitors;

namespace CarbonIT.Helpdesk.Application.Conversations;

public sealed class OpenConversation
{
    private readonly IConversationRepository _repository;
    private readonly IClock _clock;

    public OpenConversation(IConversationRepository repository, IClock clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<OpenConversationResult> HandleAsync(
        string? name,
        string? company,
        string? phone,
        string? email,
        CancellationToken cancellationToken)
    {
        Conversation conversation;
        try
        {
            conversation = Conversation.Open(name, company, phone, email, _clock.UtcNow);
        }
        catch (VisitorIdentityRejectedException)
        {
            return new OpenConversationResult.NameRequired();
        }

        await _repository.AddAsync(conversation, cancellationToken);
        return new OpenConversationResult.Opened(
            conversation.Id,
            conversation.VisitorName,
            conversation.Company,
            conversation.Phone,
            conversation.Email,
            conversation.OpenedAt);
    }
}

public abstract record OpenConversationResult
{
    private OpenConversationResult()
    {
    }

    public sealed record Opened(
        Guid Id,
        string Name,
        string Company,
        string Phone,
        string Email,
        DateTimeOffset OpenedAt) : OpenConversationResult;

    public sealed record NameRequired : OpenConversationResult;
}

public sealed class AskQuestion
{
    private readonly IConversationRepository _repository;
    private readonly IDeskAnswerer _answerer;
    private readonly IClock _clock;

    public AskQuestion(IConversationRepository repository, IDeskAnswerer answerer, IClock clock)
    {
        _repository = repository;
        _answerer = answerer;
        _clock = clock;
    }

    public async Task<AskQuestionResult> HandleAsync(Guid conversationId, string? text, CancellationToken cancellationToken)
    {
        var conversation = await _repository.GetAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return new AskQuestionResult.ConversationNotFound();
        }

        Question question;
        try
        {
            question = conversation.Ask(text, _clock.UtcNow);
        }
        catch (QuestionTextRequiredException)
        {
            return new AskQuestionResult.TextRequired();
        }

        var answer = await _answerer.AnswerAsync(question.Text, cancellationToken);
        question.Close(
            answer.Scope,
            answer.Topic,
            answer.Text,
            answer.Sources.Select(source => source.Code).ToArray());

        await _repository.SaveAsync(cancellationToken);
        return new AskQuestionResult.Saved(
            question.Id,
            conversation.VisitorName,
            question.Text,
            question.AskedAt,
            question.Topic,
            question.Scope,
            question.Answer,
            answer.Sources);
    }
}

public abstract record AskQuestionResult
{
    private AskQuestionResult()
    {
    }

    public sealed record Saved(
        Guid Id,
        string Name,
        string Text,
        DateTimeOffset AskedAt,
        string? Topic,
        string? Scope,
        string? Answer,
        IReadOnlyList<CitedSource> Sources) : AskQuestionResult;

    public sealed record TextRequired : AskQuestionResult;

    public sealed record ConversationNotFound : AskQuestionResult;
}

public sealed class RateAnswer
{
    private readonly IConversationRepository _repository;

    public RateAnswer(IConversationRepository repository)
    {
        _repository = repository;
    }

    public async Task<RateAnswerResult> HandleAsync(
        Guid conversationId,
        Guid questionId,
        string? mark,
        string? reason,
        CancellationToken cancellationToken)
    {
        var conversation = await _repository.GetAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return new RateAnswerResult.NotFound();
        }

        var question = conversation.Questions.FirstOrDefault(item => item.Id == questionId);
        if (question is null)
        {
            return new RateAnswerResult.NotFound();
        }

        try
        {
            question.Rate(mark, reason);
        }
        catch (AnswerMarkRejectedException)
        {
            return new RateAnswerResult.Rejected();
        }

        await _repository.SaveAsync(cancellationToken);
        return new RateAnswerResult.Saved(question.Id, question.Mark!, question.Reason);
    }
}

public abstract record RateAnswerResult
{
    private RateAnswerResult()
    {
    }

    public sealed record Saved(Guid Id, string Mark, string? Reason) : RateAnswerResult;

    public sealed record Rejected : RateAnswerResult;

    public sealed record NotFound : RateAnswerResult;
}

public sealed class GetConversation
{
    private readonly IConversationRepository _repository;

    public GetConversation(IConversationRepository repository)
    {
        _repository = repository;
    }

    public async Task<ConversationDetails?> HandleAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var conversation = await _repository.GetAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        var questions = conversation.Questions
            .Select(question => new QuestionDetails(
                question.Id,
                conversation.VisitorName,
                question.Text,
                question.AskedAt,
                question.Topic,
                question.Scope,
                question.Answer,
                StoredSources.Read(question.Sources),
                question.Mark,
                question.Reason))
            .ToArray();

        return new ConversationDetails(
            conversation.Id,
            conversation.VisitorName,
            conversation.Company,
            conversation.Phone,
            conversation.Email,
            conversation.OpenedAt,
            questions);
    }
}

public sealed record ConversationDetails(
    Guid Id,
    string Name,
    string Company,
    string Phone,
    string Email,
    DateTimeOffset OpenedAt,
    IReadOnlyList<QuestionDetails> Questions);

public sealed record QuestionDetails(
    Guid Id,
    string Name,
    string Text,
    DateTimeOffset AskedAt,
    string? Topic,
    string? Scope,
    string? Answer,
    IReadOnlyList<CitedSource> Sources,
    string? Mark,
    string? Reason);

internal static class StoredSources
{
    public static IReadOnlyList<CitedSource> Read(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return [];
        }

        return stored
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code => new CitedSource(code, SourceTitles.For(code)))
            .ToArray();
    }
}
