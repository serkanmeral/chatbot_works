using CarbonIT.Helpdesk.Application.Answering;
using CarbonIT.Helpdesk.Domain.Answering;

namespace CarbonIT.Helpdesk.Application.Admin;

public static class AdminActionName
{
    public const string SessionOpened = "oturum.acildi";

    public const string SessionRejected = "oturum.reddedildi";

    public const string SessionLocked = "oturum.kilit";

    public const string KeyUpdated = "anahtar.guncellendi";
}

public interface IAdminSession
{
    string Issue();

    bool Accepts(string? token);
}

public interface IAdminLogin
{
    LoginResult Try(string? password, string clientKey);
}

public abstract record LoginResult
{
    private LoginResult()
    {
    }

    public sealed record Accepted(string Token) : LoginResult;

    public sealed record Rejected : LoginResult;

    public sealed record Locked : LoginResult;
}

public interface IAdminLog
{
    Task WriteAsync(string name, CancellationToken cancellationToken);
}

public sealed record TopicCount(string? Topic, string? Scope, int Count);

public interface IQuestionReport
{
    Task<IReadOnlyList<TopicCount>> BetweenAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
}

public sealed record ReportLine(string Topic, string Scope, int Count);

public sealed class TopicReport
{
    private readonly IQuestionReport _report;

    public TopicReport(IQuestionReport report)
    {
        _report = report;
    }

    public async Task<IReadOnlyList<ReportLine>> HandleAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        if (to <= from)
        {
            return Empty();
        }

        var found = await _report.BetweenAsync(from, to, cancellationToken);
        return Topics.SelectMany(topic => Scopes.Select(scope => new ReportLine(
            topic,
            scope,
            found.Where(row => row.Topic == topic && row.Scope == scope).Sum(row => row.Count)))).ToArray();
    }

    public static IReadOnlyList<ReportLine> Empty()
    {
        return Topics.SelectMany(topic => Scopes.Select(scope => new ReportLine(topic, scope, 0))).ToArray();
    }

    private static readonly string[] Topics =
    [
        TopicLabel.Product,
        TopicLabel.Measurement,
        TopicLabel.Conditions,
        TopicLabel.Rate,
        TopicLabel.ApplicationSteps,
        TopicLabel.OutOfScope,
        TopicLabel.Other,
    ];

    private static readonly string[] Scopes = [AnswerScope.Grounded, AnswerScope.OutOfScope];
}

public sealed record ReactionLine(
    Guid Id,
    string Name,
    string Company,
    string Phone,
    string Email,
    string Question,
    string? Topic,
    string? Scope,
    string Mark,
    string? Reason,
    string Sources,
    DateTimeOffset AskedAt);

public interface IReactionList
{
    Task<IReadOnlyList<ReactionLine>> BetweenAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
}

public sealed class ReactionReport
{
    private readonly IReactionList _list;

    public ReactionReport(IReactionList list)
    {
        _list = list;
    }

    public async Task<IReadOnlyList<ReactionLine>> HandleAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        if (to <= from)
        {
            return [];
        }

        var rows = await _list.BetweenAsync(from, to, cancellationToken);
        return rows
            .Select(row => row with { Sources = SourceList.Titles(row.Sources) })
            .ToArray();
    }
}

public sealed record QuestionLine(
    Guid Id,
    string Name,
    string Company,
    string Phone,
    string Email,
    string Question,
    string? Answer,
    string? Mark,
    string? Reason,
    DateTimeOffset AskedAt);

public interface IQuestionList
{
    Task<IReadOnlyList<QuestionLine>> BetweenAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        string topic,
        string scope,
        CancellationToken cancellationToken);
}

public sealed class QuestionSheet
{
    private readonly IQuestionList _list;

    public QuestionSheet(IQuestionList list)
    {
        _list = list;
    }

    public Task<IReadOnlyList<QuestionLine>> HandleAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        string? topic,
        string? scope,
        CancellationToken cancellationToken)
    {
        if (to <= from || string.IsNullOrWhiteSpace(topic) || string.IsNullOrWhiteSpace(scope))
        {
            return Task.FromResult<IReadOnlyList<QuestionLine>>([]);
        }

        return _list.BetweenAsync(from, to, topic, scope, cancellationToken);
    }
}

internal static class SourceList
{
    public static string Titles(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return "";
        }

        return string.Join(", ", stored
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(SourceTitles.For));
    }
}

public interface ILlmKeyStore
{
    Task<DateTimeOffset> UpdateAsync(string key, CancellationToken cancellationToken);

    DateTimeOffset? UpdatedAt { get; }
}

public sealed class UpdateLlmKey
{
    private readonly ILlmKeyStore _store;
    private readonly IAdminLog _log;

    public UpdateLlmKey(ILlmKeyStore store, IAdminLog log)
    {
        _store = store;
        _log = log;
    }

    public async Task<KeyUpdateResult> HandleAsync(string? key, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return new KeyUpdateResult.Missing();
        }

        var updatedAt = await _store.UpdateAsync(key.Trim(), cancellationToken);
        await _log.WriteAsync(AdminActionName.KeyUpdated, cancellationToken);
        return new KeyUpdateResult.Stored(updatedAt);
    }
}

public abstract record KeyUpdateResult
{
    private KeyUpdateResult()
    {
    }

    public sealed record Stored(DateTimeOffset UpdatedAt) : KeyUpdateResult;

    public sealed record Missing : KeyUpdateResult;
}
