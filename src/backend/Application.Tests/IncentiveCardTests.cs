using CarbonIT.Helpdesk.Application;
using CarbonIT.Helpdesk.Application.Indexing;
using CarbonIT.Helpdesk.Application.Incentives;
using CarbonIT.Helpdesk.Domain.Incentives;

namespace CarbonIT.Helpdesk.Application.Tests;

public sealed class IncentiveCardTests
{
    private const string OlderCall = """
        2023 yılı çağrısı. Destek oranı %60. Üst limit 5.000.000 TL. Son başvuru tarihi 31.12.2023.
        2026-01 çağrısı. Destek oranı %70. Üst limit 7.000.000 TL. Son başvuru tarihi 30.06.2026.
        """;

    [Fact]
    public void Call_2023_does_not_change_the_2026_rate()
    {
        var figures = IncentiveFiguresReader.Extract(OlderCall, OlderCall);

        Assert.Equal("%70", figures.Rate);
        Assert.Equal("7.000.000 TL", figures.Limit);
        Assert.Equal("30.06.2026", figures.Deadline);
        Assert.DoesNotContain("60", figures.Rate);
    }

    [Fact]
    public void Early_payment_percent_is_not_the_support_rate()
    {
        const string call = """
            16 Kasım 2026 tarihinde açılır. Erken ödeme destek tutarının %50'sine kadardır.
            Aylık üst limiti brüt asgari ücretin 2 katıdır.
            Destek Üst Limiti Toplam 7.000.000 TL. Destek Oranı % 70.
            2023-01 çağrısı için geçerli mevzuat. Destek oranı %60.
            """;

        var figures = IncentiveFiguresReader.Extract(call, call);

        Assert.Equal("%70", figures.Rate);
        Assert.Equal("7.000.000 TL", figures.Limit);
    }

    [Fact]
    public void Call_windows_supply_the_deadline_when_the_label_is_absent()
    {
        const string page = """
            2026 - 01 Sanayide Temiz ve Döngüsel Ekonomi.
            İşgücü Yönetimi Prosedürü (9 Ocak 2023)
            Destek Üst Limiti 7.000.000 TL Destek Oranı %70
            """;
        const string call = """
            2026-01 çağrısı. Destek Oranı % 70. Destek Üst Limiti Toplam 7.000.000 TL.
            2023 yılı belgesi.
            Ön Başvuru Tarihleri 16 Kasım 2026 - 9 Aralık 2026
            Ön Başvuru 16 Kasım 2026 - 9 Aralık 2026 (23:59:59)
            Birinci Aşama Değerlendirmesi sonuçları 18 Aralık 2026 tarihinde ilan edilir.
            Proje Başvurusu 21 Aralık 2026 - 31 Ocak 2027 (23:59:59)
            2023 yılı çağrısı. Ön Başvuru 1 Ocak 2023 - 2 Şubat 2023 (23:59:59). Son başvuru tarihi 31.12.2023.
            """;

        var figures = IncentiveFiguresReader.Extract(page, call);

        Assert.Equal("%70", figures.Rate);
        Assert.Equal("7.000.000 TL", figures.Limit);
        Assert.Equal(
            "ön başvuru 9 Aralık 2026 saat 23:59:59, proje başvurusu 31 Ocak 2027 saat 23:59:59",
            figures.Deadline);
    }

    [Fact]
    public void Conflicting_figures_are_left_empty()
    {
        const string page = "2026 çağrısı. Destek oranı %70. Üst limit 7.000.000 TL.";
        const string call = "2026 çağrısı. Destek oranı %80. Üst limit 7.000.000 TL.";

        var figures = IncentiveFiguresReader.Extract(page, call);

        Assert.Null(figures.Rate);
        Assert.Equal("7.000.000 TL", figures.Limit);
    }

    [Fact]
    public async Task Only_the_program_page_and_the_2026_call_supply_numbers()
    {
        var reader = new RecordingReader();
        var repository = new MemoryCards();
        var command = new RefreshIncentiveCard(new MixedCatalog(), reader, repository, new FixedClock());

        await command.HandleAsync(CancellationToken.None);

        Assert.Equal(
            ["https://kosgeb.gov.tr/fixture", "docs/cagri.pdf"],
            reader.Places);
        Assert.Equal("%70", repository.Card!.Rate);
        Assert.DoesNotContain("80", repository.Card.Summary);
    }

    [Fact]
    public async Task Unapproved_card_is_not_returned_to_the_answerer()
    {
        var repository = new MemoryCards();
        repository.Card = IncentiveCard.Create("%70", "7.000.000 TL", "30.06.2026", "Destek oranı %70.", "hash", DateTimeOffset.UnixEpoch);
        var reader = new ApprovedIncentiveGate(repository);

        Assert.Null(await reader.GetAsync(CancellationToken.None));
    }

    private sealed class MixedCatalog : ISourceCatalog
    {
        public IReadOnlyList<RegistryEntry> Read()
        {
            return
            [
                new RegistryEntry("tanitim", "tanitim", "docs/tanitim.pdf"),
                new RegistryEntry(IncentiveSourceCodes.Program, "resmi_program", "https://kosgeb.gov.tr/fixture"),
                new RegistryEntry(IncentiveSourceCodes.Call, "cagri", "docs/cagri.pdf"),
                new RegistryEntry("ankarabt", "kurum", "https://www.ankarabt.com/tr/"),
            ];
        }
    }

    private sealed class RecordingReader : ISourceTextReader
    {
        public List<string> Places { get; } = [];

        public Task<string> ReadAsync(string place, CancellationToken cancellationToken)
        {
            Places.Add(place);
            if (place.Contains("tanitim", StringComparison.Ordinal) || place.Contains("ankarabt", StringComparison.Ordinal))
            {
                return Task.FromResult("2026 tanıtım. Destek oranı %80. Üst limit 9.000.000 TL.");
            }

            return Task.FromResult("""
                2023 yılı çağrısı. Destek oranı %60. Üst limit 5.000.000 TL.
                2026-01 çağrısı. Destek oranı %70. Üst limit 7.000.000 TL. Son başvuru tarihi 30.06.2026.
                """);
        }
    }

    private sealed class MemoryCards : IIncentiveCardRepository
    {
        public IncentiveCard? Card { get; set; }

        public Task<IncentiveCard?> GetAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(Card);
        }

        public Task AddAsync(IncentiveCard card, CancellationToken cancellationToken)
        {
            Card = card;
            return Task.CompletedTask;
        }

        public Task SaveAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class ApprovedIncentiveGate : IApprovedIncentiveCard
    {
        private readonly IIncentiveCardRepository _repository;

        public ApprovedIncentiveGate(IIncentiveCardRepository repository)
        {
            _repository = repository;
        }

        public async Task<ApprovedIncentiveCard?> GetAsync(CancellationToken cancellationToken)
        {
            var card = await _repository.GetAsync(cancellationToken);
            if (card is null || !card.IsApproved)
            {
                return null;
            }

            return new ApprovedIncentiveCard(card.Summary);
        }
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 11, 29, 0, 0, 0, TimeSpan.Zero);
    }
}
