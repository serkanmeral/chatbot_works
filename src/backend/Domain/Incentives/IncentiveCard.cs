namespace CarbonIT.Helpdesk.Domain.Incentives;

public sealed class IncentiveCard
{
    private IncentiveCard()
    {
        ContentHash = "";
        Summary = "";
    }

    public Guid Id { get; private set; }

    public string? Rate { get; private set; }

    public string? Limit { get; private set; }

    public string? Deadline { get; private set; }

    public string Summary { get; private set; }

    public string ContentHash { get; private set; }

    public DateTimeOffset FetchedAt { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }

    public string? ApprovedHash { get; private set; }

    public bool IsApproved => ApprovedAt is not null && ApprovedHash == ContentHash;

    public static IncentiveCard Create(string? rate, string? limit, string? deadline, string summary, string contentHash, DateTimeOffset fetchedAt)
    {
        return new IncentiveCard
        {
            Id = Guid.NewGuid(),
            Rate = rate,
            Limit = limit,
            Deadline = deadline,
            Summary = summary,
            ContentHash = contentHash,
            FetchedAt = fetchedAt,
        };
    }

    public void Revise(string? rate, string? limit, string? deadline, string summary, string contentHash, DateTimeOffset fetchedAt)
    {
        var changed = contentHash != ContentHash;
        Rate = rate;
        Limit = limit;
        Deadline = deadline;
        Summary = summary;
        ContentHash = contentHash;
        FetchedAt = fetchedAt;
        if (changed)
        {
            ApprovedAt = null;
            ApprovedHash = null;
        }
    }

    public void Approve(DateTimeOffset approvedAt)
    {
        if (string.IsNullOrWhiteSpace(Summary))
        {
            throw new IncentiveCardNotApprovableException();
        }

        ApprovedAt = approvedAt;
        ApprovedHash = ContentHash;
    }
}

public sealed class IncentiveCardNotApprovableException : Exception
{
    public IncentiveCardNotApprovableException()
        : base("Onaylanacak sayı yok.")
    {
    }
}
