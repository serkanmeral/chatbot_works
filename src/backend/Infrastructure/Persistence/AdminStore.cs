using CarbonIT.Helpdesk.Application;
using CarbonIT.Helpdesk.Application.Admin;
using CarbonIT.Helpdesk.Domain.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CarbonIT.Helpdesk.Infrastructure.Persistence;

public sealed class AdminLog : IAdminLog
{
    private readonly HelpdeskDbContext _db;
    private readonly IClock _clock;

    public AdminLog(HelpdeskDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task WriteAsync(string name, CancellationToken cancellationToken)
    {
        _db.AdminActions.Add(AdminAction.Record(name, _clock.UtcNow));
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class QuestionReport : IQuestionReport
{
    private readonly HelpdeskDbContext _db;

    public QuestionReport(HelpdeskDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TopicCount>> BetweenAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        return await _db.Questions
            .Where(question => question.AskedAt >= from && question.AskedAt < to)
            .GroupBy(question => new { question.Topic, question.Scope })
            .Select(group => new TopicCount(group.Key.Topic, group.Key.Scope, group.Count()))
            .ToListAsync(cancellationToken);
    }
}

public sealed class ReactionList : IReactionList
{
    private readonly HelpdeskDbContext _db;

    public ReactionList(HelpdeskDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ReactionLine>> BetweenAsync(DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken)
    {
        return await (
            from question in _db.Questions
            join conversation in _db.Conversations on question.ConversationId equals conversation.Id
            where question.AskedAt >= start && question.AskedAt < end && question.Mark != null
            orderby question.AskedAt descending
            select new ReactionLine(
                question.Id,
                conversation.VisitorName,
                conversation.Company,
                conversation.Phone,
                conversation.Email,
                question.Text,
                question.Topic,
                question.Scope,
                question.Mark ?? "",
                question.Reason,
                question.Sources ?? "",
                question.AskedAt))
            .ToListAsync(cancellationToken);
    }
}

public sealed class QuestionList : IQuestionList
{
    private readonly HelpdeskDbContext _db;

    public QuestionList(HelpdeskDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<QuestionLine>> BetweenAsync(
        DateTimeOffset start,
        DateTimeOffset end,
        string topic,
        string scope,
        CancellationToken cancellationToken)
    {
        return await (
            from question in _db.Questions
            join conversation in _db.Conversations on question.ConversationId equals conversation.Id
            where question.AskedAt >= start && question.AskedAt < end
                && question.Topic == topic
                && question.Scope == scope
            orderby question.AskedAt descending
            select new QuestionLine(
                question.Id,
                conversation.VisitorName,
                conversation.Company,
                conversation.Phone,
                conversation.Email,
                question.Text,
                question.Answer,
                question.Mark,
                question.Reason,
                question.AskedAt))
            .ToListAsync(cancellationToken);
    }
}

public sealed class FileLlmKeyStore : ILlmKeyStore
{
    private readonly LlmCredentials _credentials;
    private readonly IClock _clock;
    private readonly ILogger<FileLlmKeyStore> _logger;
    private readonly string? _path;

    public FileLlmKeyStore(
        LlmCredentials credentials,
        IConfiguration configuration,
        IClock clock,
        ILogger<FileLlmKeyStore> logger)
    {
        _credentials = credentials;
        _clock = clock;
        _logger = logger;
        _path = configuration["Llm:KeyFile"];
    }

    public DateTimeOffset? UpdatedAt => _credentials.UpdatedAt;

    public async Task<DateTimeOffset> UpdateAsync(string key, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_path))
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(_path, key, cancellationToken);
        }

        var updatedAt = _clock.UtcNow;
        _credentials.ApiKey = key;
        _credentials.UpdatedAt = updatedAt;
        _logger.LogInformation("Model anahtarı güncellendi.");
        return updatedAt;
    }
}
