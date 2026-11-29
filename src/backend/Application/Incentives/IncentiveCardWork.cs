using System.Text.RegularExpressions;
using CarbonIT.Helpdesk.Application;
using CarbonIT.Helpdesk.Application.Indexing;
using CarbonIT.Helpdesk.Domain.Incentives;

namespace CarbonIT.Helpdesk.Application.Incentives;

public static class IncentiveSourceCodes
{
    public const string Program = "kosgeb-yesil-sanayi";

    public const string Call = "cagri-2026-01";
}

public sealed record IncentiveFigures(string? Rate, string? Limit, string? Deadline);

public static class IncentiveText
{
    public static string Format(string? rate, string? limit, string? deadline)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(rate))
        {
            parts.Add($"Destek oranı {rate}.");
        }

        if (!string.IsNullOrWhiteSpace(limit))
        {
            parts.Add($"Üst limit {limit}.");
        }

        if (!string.IsNullOrWhiteSpace(deadline))
        {
            parts.Add($"Son başvuru tarihi {deadline}.");
        }

        return string.Join(" ", parts);
    }
}

public static partial class IncentiveFiguresReader
{
    public static IncentiveFigures Extract(string? programText, string? callText)
    {
        var program = Read2026(programText);
        var call = Read2026(callText);
        return new IncentiveFigures(
            Agree(program.Rate, call.Rate),
            Agree(program.Limit, call.Limit),
            Agree(program.Deadline, call.Deadline));
    }

    private static IncentiveFigures Read2026(string? text)
    {
        return new IncentiveFigures(
            Labeled2026(text, RatePattern(), match => $"%{match.Groups["n"].Value}"),
            Labeled2026(text, LimitPattern(), match => $"{match.Groups["n"].Value} TL"),
            ReadDeadline(text));
    }

    private static string? ReadDeadline(string? text)
    {
        var labeled = Labeled2026(text, DeadlinePattern(), match => match.Groups["n"].Value);
        if (labeled is not null)
        {
            return labeled;
        }

        var pre = WindowClose(text, PreApplicationPattern());
        var project = WindowClose(text, ProjectApplicationPattern());
        if (pre is null)
        {
            return project is null ? null : $"proje başvurusu {project}";
        }

        return project is null
            ? $"ön başvuru {pre}"
            : $"ön başvuru {pre}, proje başvurusu {project}";
    }

    private static string? WindowClose(string? text, Regex pattern)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        string? found = null;
        foreach (Match match in pattern.Matches(text))
        {
            if (!match.Value.Contains("2026", StringComparison.Ordinal))
            {
                continue;
            }

            var clock = match.Groups["clock"].Success ? $" saat {match.Groups["clock"].Value}" : "";
            var formatted = match.Groups["end"].Value + clock;
            if (found is null || (clock.Length > 0 && !found.Contains("saat", StringComparison.Ordinal)))
            {
                found = formatted;
            }
        }

        return found;
    }

    private static string? Labeled2026(string? text, Regex pattern, Func<Match, string> format)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        foreach (Match match in pattern.Matches(text))
        {
            if (GoverningCallYear(text, match.Index) == "2026")
            {
                return format(match);
            }
        }

        return null;
    }

    private static string? GoverningCallYear(string text, int index)
    {
        var start = Math.Max(0, index - 4000);
        var markers = CallYearPattern().Matches(text[start..index]);
        if (markers.Count == 0)
        {
            return null;
        }

        return markers[^1].Groups["year"].Value;
    }

    private static string? Agree(string? left, string? right)
    {
        if (left is null)
        {
            return right;
        }

        if (right is null)
        {
            return left;
        }

        return left == right ? left : null;
    }

    [GeneratedRegex(@"destek oranı\s*%\s*(?<n>\d{1,3})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RatePattern();

    [GeneratedRegex(@"üst limiti?\s*(?:toplam\s*)?(?<n>\d{1,3}(?:\.\d{3})+)\s*TL", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LimitPattern();

    [GeneratedRegex(@"son başvuru tarihi\s*(?<n>\d{2}\.\d{2}\.\d{4})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeadlinePattern();

    [GeneratedRegex(
        @"ön başvuru(?:\s+tarihleri)?\s+\d{1,2}\s+\p{L}+\s+\d{4}\s*[-–]\s*(?<end>\d{1,2}\s+(?:Ocak|Şubat|Mart|Nisan|Mayıs|Haziran|Temmuz|Ağustos|Eylül|Ekim|Kasım|Aralık)\s+\d{4})(?:\s*\((?<clock>\d{2}:\d{2}:\d{2})\))?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PreApplicationPattern();

    [GeneratedRegex(
        @"proje başvuru(?:su| tarihleri)\s+\d{1,2}\s+\p{L}+\s+\d{4}\s*[-–]\s*(?<end>\d{1,2}\s+(?:Ocak|Şubat|Mart|Nisan|Mayıs|Haziran|Temmuz|Ağustos|Eylül|Ekim|Kasım|Aralık)\s+\d{4})(?:\s*\((?<clock>\d{2}:\d{2}:\d{2})\))?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ProjectApplicationPattern();

    [GeneratedRegex(@"(?<year>2026)(?:\s*-\s*01)?|(?<year>2023)(?:\s*yılı|\s*-\s*0[12]|\s*çağr)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CallYearPattern();
}

public interface IIncentiveCardRepository
{
    Task<IncentiveCard?> GetAsync(CancellationToken cancellationToken);

    Task AddAsync(IncentiveCard card, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);
}

public sealed record IncentiveCardStatus(
    bool Approved,
    DateTimeOffset? FetchedAt,
    string? Summary,
    string? Rate,
    string? Limit,
    string? Deadline);

public sealed class RefreshIncentiveCard
{
    private readonly ISourceCatalog _catalog;
    private readonly ISourceTextReader _reader;
    private readonly IIncentiveCardRepository _repository;
    private readonly IClock _clock;

    public RefreshIncentiveCard(
        ISourceCatalog catalog,
        ISourceTextReader reader,
        IIncentiveCardRepository repository,
        IClock clock)
    {
        _catalog = catalog;
        _reader = reader;
        _repository = repository;
        _clock = clock;
    }

    public async Task<IncentiveCardStatus> HandleAsync(CancellationToken cancellationToken)
    {
        var entries = _catalog.Read();
        var program = entries.FirstOrDefault(entry => entry.Code == IncentiveSourceCodes.Program);
        var call = entries.FirstOrDefault(entry => entry.Code == IncentiveSourceCodes.Call);
        if (program is null || call is null)
        {
            throw new InvalidOperationException("Teşvik kartının kaynakları kayıtta yok.");
        }

        var programText = await _reader.ReadAsync(program.Place, cancellationToken);
        var callText = await _reader.ReadAsync(call.Place, cancellationToken);
        var figures = IncentiveFiguresReader.Extract(programText, callText);
        var summary = IncentiveText.Format(figures.Rate, figures.Limit, figures.Deadline);
        var hash = ContentHash.Compute(summary);
        var existing = await _repository.GetAsync(cancellationToken);
        if (existing is null)
        {
            await _repository.AddAsync(
                IncentiveCard.Create(figures.Rate, figures.Limit, figures.Deadline, summary, hash, _clock.UtcNow),
                cancellationToken);
        }
        else
        {
            existing.Revise(figures.Rate, figures.Limit, figures.Deadline, summary, hash, _clock.UtcNow);
            await _repository.SaveAsync(cancellationToken);
        }

        var stored = await _repository.GetAsync(cancellationToken);
        return ToStatus(stored);
    }

    public static IncentiveCardStatus ToStatus(IncentiveCard? card)
    {
        if (card is null)
        {
            return new IncentiveCardStatus(false, null, null, null, null, null);
        }

        return new IncentiveCardStatus(
            card.IsApproved,
            card.FetchedAt,
            card.Summary,
            card.Rate,
            card.Limit,
            card.Deadline);
    }
}

public sealed class ApproveIncentiveCard
{
    private readonly IIncentiveCardRepository _repository;
    private readonly IClock _clock;

    public ApproveIncentiveCard(IIncentiveCardRepository repository, IClock clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<IncentiveCardStatus?> HandleAsync(CancellationToken cancellationToken)
    {
        var card = await _repository.GetAsync(cancellationToken);
        if (card is null)
        {
            return null;
        }

        card.Approve(_clock.UtcNow);
        await _repository.SaveAsync(cancellationToken);
        return RefreshIncentiveCard.ToStatus(card);
    }
}

public sealed record ApprovedIncentiveCard(string Summary);

public interface IApprovedIncentiveCard
{
    Task<ApprovedIncentiveCard?> GetAsync(CancellationToken cancellationToken);
}
