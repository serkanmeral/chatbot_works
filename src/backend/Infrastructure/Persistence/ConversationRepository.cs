using CarbonIT.Helpdesk.Application.Conversations;
using CarbonIT.Helpdesk.Domain.Conversations;
using Microsoft.EntityFrameworkCore;

namespace CarbonIT.Helpdesk.Infrastructure.Persistence;

public sealed class ConversationRepository : IConversationRepository
{
    private readonly HelpdeskDbContext _db;

    public ConversationRepository(HelpdeskDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Conversation conversation, CancellationToken cancellationToken)
    {
        await _db.Conversations.AddAsync(conversation, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Conversation?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return _db.Conversations
            .Include(conversation => conversation.Questions)
            .FirstOrDefaultAsync(conversation => conversation.Id == id, cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}
