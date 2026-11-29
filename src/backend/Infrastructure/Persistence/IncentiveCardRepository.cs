using CarbonIT.Helpdesk.Application.Incentives;
using CarbonIT.Helpdesk.Domain.Incentives;
using Microsoft.EntityFrameworkCore;

namespace CarbonIT.Helpdesk.Infrastructure.Persistence;

public sealed class IncentiveCardRepository : IIncentiveCardRepository
{
    private readonly HelpdeskDbContext _db;

    public IncentiveCardRepository(HelpdeskDbContext db)
    {
        _db = db;
    }

    public Task<IncentiveCard?> GetAsync(CancellationToken cancellationToken)
    {
        return _db.IncentiveCards.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(IncentiveCard card, CancellationToken cancellationToken)
    {
        await _db.IncentiveCards.AddAsync(card, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class ApprovedIncentiveCardReader : IApprovedIncentiveCard
{
    private readonly IIncentiveCardRepository _repository;

    public ApprovedIncentiveCardReader(IIncentiveCardRepository repository)
    {
        _repository = repository;
    }

    public async Task<ApprovedIncentiveCard?> GetAsync(CancellationToken cancellationToken)
    {
        var card = await _repository.GetAsync(cancellationToken);
        if (card is null || !card.IsApproved || string.IsNullOrWhiteSpace(card.Summary))
        {
            return null;
        }

        return new ApprovedIncentiveCard(card.Summary);
    }
}
