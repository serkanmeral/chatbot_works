using CarbonIT.Helpdesk.Application.Answering;
using CarbonIT.Helpdesk.Application.Incentives;
using CarbonIT.Helpdesk.Domain.Answering;

namespace CarbonIT.Helpdesk.Application.Tests;

public sealed class AnsweringTests
{
    [Fact]
    public async Task Product_question_cites_the_product_page()
    {
        var answerer = Answerer(
            new FixedSearch(
            [
                new Passage("ankarabt", "AnkaraBT menüsü."),
                new Passage("carbonit", "ISO 14064 kapsamındadır."),
            ]),
            new PassageAnswerComposer());

        var answer = await answerer.AnswerAsync("CarbonIT hangi standartları kapsar?", CancellationToken.None);

        Assert.Equal(TopicLabel.Product, answer.Topic);
        Assert.Equal("carbonit", Assert.Single(answer.Sources).Code);
        Assert.Contains("ISO 14064 kapsamındadır.", answer.Text);
        Assert.DoesNotContain("AnkaraBT menüsü.", answer.Text);
    }

    [Fact]
    public async Task Address_question_keeps_the_institution_page()
    {
        var answerer = Answerer(
            new FixedSearch([new Passage("ankarabt", "Kızılırmak Mah.")]),
            new PassageAnswerComposer());

        var answer = await answerer.AnswerAsync("AnkaraBT iletişim adresi nedir?", CancellationToken.None);

        Assert.Equal("ankarabt", Assert.Single(answer.Sources).Code);
        Assert.Contains("Kızılırmak Mah.", answer.Text);
    }

    [Fact]
    public async Task A_firm_specific_question_gets_no_ruling()
    {
        var search = new FixedSearch([new Passage("kosgeb-yesil-sanayi", "KOBİ'ler başvurabilir.")]);
        var answerer = Answerer(search, new PassageAnswerComposer());

        var answer = await answerer.AnswerAsync("Firmamız bu teşvikten yararlanabilir mi?", CancellationToken.None);

        Assert.Equal(TopicLabel.Conditions, answer.Topic);
        Assert.Equal(FixedAnswers.NoRuling, answer.Text);
        Assert.Empty(answer.Sources);
        Assert.Equal(0, search.Calls);
    }

    [Fact]
    public void Who_question_also_searches_the_program_words()
    {
        var tokens = SearchTokens.For("Teşvik kimlere açık?");

        Assert.Contains("destek", tokens);
        Assert.Contains("kobi", tokens);
    }

    [Fact]
    public void Address_question_also_searches_the_word_stem()
    {
        var tokens = SearchTokens.For("AnkaraBT iletişim adresi nedir?");

        Assert.Contains("adresi", tokens);
        Assert.Contains("adres", tokens);
        Assert.Contains("ankarabt", tokens);
    }

    [Fact]
    public void Weather_question_stays_a_single_short_token()
    {
        Assert.Equal(["hava"], SearchTokens.For("Bugün hava nasıl?"));
    }

    [Fact]
    public void A_short_product_token_grounds_and_a_short_common_word_does_not()
    {
        Assert.True(SearchTokens.Grounds("SKDM uyumlu rapor hazırlanır.", ["skdm"]));
        Assert.True(SearchTokens.Grounds("CBAM raporu hazırlanır.", ["cbam"]));
        Assert.True(SearchTokens.Grounds("ISO 14064 kapsamındadır.", ["iso"]));
        Assert.False(SearchTokens.Grounds("Hava durumu raporu.", ["hava"]));
        Assert.Equal(TopicLabel.Product, QuestionSignals.TopicFor("SKDM nedir?", true));
        Assert.Equal(TopicLabel.Product, QuestionSignals.TopicFor("CBAM nedir?", true));
    }

    [Fact]
    public void Card_figures_are_removed_from_a_passage()
    {
        var text = CardFigureRedactor.Strip(
            "Sistem üzerinden ön başvuru yapılır. Destek Oranı % 70. Üst limit 7.000.000 TL. Ön Başvuru 16 Kasım 2026 - 9 Aralık 2026 (23:59:59). ISO 14064 kapsamındadır.");

        Assert.DoesNotContain("%", text);
        Assert.DoesNotContain("7.000.000", text);
        Assert.DoesNotContain("Kasım 2026", text);
        Assert.DoesNotContain("Aralık 2026", text);
        Assert.DoesNotContain("23:59:59", text);
        Assert.Contains("Sistem üzerinden ön başvuru yapılır.", text);
        Assert.Contains("ISO 14064 kapsamındadır.", text);
    }

    [Fact]
    public void Pre_application_when_question_also_searches_basvuru()
    {
        var tokens = SearchTokens.For("Ön kayıt başvurusu ne zaman?");

        Assert.Contains("başvuru", tokens);
        Assert.Contains("kayıt", tokens);
        Assert.DoesNotContain("başvuru", SearchTokens.For("Ön kayıt nedir?"));
    }

    [Fact]
    public async Task Pre_application_when_question_keeps_the_calendar_and_drops_the_rate()
    {
        var composer = new RecordingComposer("Ön başvuru 16 Kasım 2026 ile 9 Aralık 2026 arasındadır.");
        var answerer = Answerer(
            new FixedSearch(
            [
                new Passage(
                    "cagri-2026-01",
                    "Ön Başvuru 16 Kasım 2026 - 9 Aralık 2026 (23:59:59). Destek Oranı % 70. Üst limit 7.000.000 TL."),
            ]),
            composer);

        var answer = await answerer.AnswerAsync("Ön kayıt başvurusu ne zaman?", CancellationToken.None);

        var body = Assert.Single(composer.Seen).Body;
        Assert.Contains("16 Kasım 2026", body);
        Assert.Contains("9 Aralık 2026", body);
        Assert.Contains("23:59:59", body);
        Assert.DoesNotContain("%", body);
        Assert.DoesNotContain("7.000.000", body);
        Assert.Equal(TopicLabel.ApplicationSteps, answer.Topic);
        Assert.Equal("cagri-2026-01", Assert.Single(answer.Sources).Code);
    }

    [Fact]
    public async Task Pre_application_how_question_still_loses_the_calendar()
    {
        var composer = new RecordingComposer("Sistem üzerinden yapılır.");
        var answerer = Answerer(
            new FixedSearch(
            [
                new Passage(
                    "cagri-2026-01",
                    "Ön başvuru Sistem üzerinden yapılır. Takvim 9 Aralık 2026 saat 23:59:59."),
            ]),
            composer);

        await answerer.AnswerAsync("Ön başvuru nasıl olur?", CancellationToken.None);

        var body = Assert.Single(composer.Seen).Body;
        Assert.DoesNotContain("Aralık 2026", body);
        Assert.DoesNotContain("23:59:59", body);
        Assert.Contains("Ön başvuru Sistem üzerinden yapılır.", body);
    }

    [Fact]
    public async Task Application_answer_does_not_receive_call_dates_or_rates()
    {
        var composer = new RecordingComposer("iki aşama");
        var answerer = Answerer(
            new FixedSearch(
            [
                new Passage(
                    "cagri-2026-01",
                    "Ön başvuru Sistem üzerinden yapılır. Destek Oranı % 70. Takvim 9 Aralık 2026 saat 23:59:59."),
            ]),
            composer);

        await answerer.AnswerAsync("Başvuru nasıl yapılır?", CancellationToken.None);

        var body = Assert.Single(composer.Seen).Body;
        Assert.DoesNotContain("70", body);
        Assert.DoesNotContain("Aralık 2026", body);
        Assert.Contains("Ön başvuru Sistem üzerinden yapılır.", body);
    }

    [Fact]
    public async Task A_passage_is_quoted_and_its_source_is_returned()
    {
        var composer = new RecordingComposer("ISO 14064 kapsamındadır.");
        var answerer = Answerer(
            new FixedSearch([new Passage("carbonit", "ISO 14064 kapsamındadır.")]),
            composer);

        var answer = await answerer.AnswerAsync("CarbonIT hangi standartları kapsar?", CancellationToken.None);

        Assert.Equal(AnswerScope.Grounded, answer.Scope);
        Assert.Equal(TopicLabel.Product, answer.Topic);
        Assert.Contains("ISO 14064 kapsamındadır.", answer.Text);
        Assert.Equal("carbonit", Assert.Single(answer.Sources).Code);
        Assert.Equal(1, composer.Calls);
    }

    [Fact]
    public async Task Missing_passage_returns_the_fixed_refusal_without_calling_the_composer()
    {
        var composer = new RecordingComposer("serbest cevap");
        var answerer = Answerer(new FixedSearch([]), composer);

        var answer = await answerer.AnswerAsync("Bugün hava nasıl?", CancellationToken.None);

        Assert.Equal(AnswerScope.OutOfScope, answer.Scope);
        Assert.Equal(TopicLabel.OutOfScope, answer.Topic);
        Assert.Equal(FixedAnswers.OutOfScope, answer.Text);
        Assert.Empty(answer.Sources);
        Assert.Equal(0, composer.Calls);
    }

    [Fact]
    public async Task Rate_questions_do_not_quote_passage_numbers()
    {
        var composer = new RecordingComposer("%70 ve 7000000 TL");
        var answerer = Answerer(
            new FixedSearch([new Passage("cagri-2026-01", "Destek oranı %70, üst limit 7000000 TL.")]),
            composer);

        var answer = await answerer.AnswerAsync("Destek oranı yüzde kaç?", CancellationToken.None);

        Assert.Equal(TopicLabel.Rate, answer.Topic);
        Assert.Equal(FixedAnswers.RateWithheld, answer.Text);
        Assert.DoesNotContain("%", answer.Text);
        Assert.DoesNotContain("7000000", answer.Text);
        Assert.Empty(answer.Sources);
        Assert.Equal(0, composer.Calls);
    }

    [Fact]
    public async Task Money_questions_stay_on_the_card()
    {
        foreach (var question in new[]
        {
            "KOSGEB ne kadar destek veriyor?",
            "Destek tutarı nedir?",
            "Yeşil sanayi desteği kaç TL?",
            "Son gün ne zaman?",
        })
        {
            var search = new FixedSearch([new Passage("cagri-2026-01", "Destek üst limiti 7.000.000 TL. Destek oranı %70.")]);
            var answerer = Answerer(search, new PassageAnswerComposer());

            var answer = await answerer.AnswerAsync(question, CancellationToken.None);

            Assert.Equal(FixedAnswers.RateWithheld, answer.Text);
            Assert.Empty(answer.Sources);
            Assert.Equal(0, search.Calls);
        }
    }

    [Fact]
    public async Task Update_question_is_not_a_deadline()
    {
        var search = new FixedSearch([new Passage("carbonit", "Sürüm notu yayında.")]);
        var answerer = Answerer(search, new PassageAnswerComposer());

        var answer = await answerer.AnswerAsync("Son güncelleme nedir?", CancellationToken.None);

        Assert.NotEqual(FixedAnswers.RateWithheld, answer.Text);
        Assert.Equal(1, search.Calls);
    }

    [Fact]
    public async Task Duration_question_is_not_a_rate_question()
    {
        var search = new FixedSearch([new Passage("carbonit", "Ölçüm birkaç hafta sürer.")]);
        var answerer = Answerer(search, new PassageAnswerComposer());

        var answer = await answerer.AnswerAsync("Ölçüm ne kadar sürer?", CancellationToken.None);

        Assert.Equal(TopicLabel.Measurement, answer.Topic);
        Assert.Contains("birkaç hafta", answer.Text);
        Assert.Equal(1, search.Calls);
    }

    [Fact]
    public async Task Approved_card_is_the_rate_source()
    {
        var search = new FixedSearch([new Passage("tanitim", "Destek oranı %80.")]);
        var composer = new RecordingComposer("%80");
        var answerer = Answerer(
            search,
            composer,
            new FixedCard("Destek oranı %70. Üst limit 7.000.000 TL."));

        var answer = await answerer.AnswerAsync("Destek oranı yüzde kaç?", CancellationToken.None);

        Assert.Equal(AnswerScope.Grounded, answer.Scope);
        Assert.Equal("Destek oranı %70. Üst limit 7.000.000 TL.", answer.Text);
        Assert.DoesNotContain("%80", answer.Text);
        Assert.Contains(answer.Sources, source => source.Code == IncentiveSourceCodes.Program);
        Assert.Contains(answer.Sources, source => source.Code == IncentiveSourceCodes.Call);
        Assert.Equal(0, composer.Calls);
        Assert.Equal(0, search.Calls);
    }

    [Fact]
    public async Task Composer_failure_returns_the_generic_message()
    {
        var answerer = Answerer(
            new FixedSearch([new Passage("carbonit", "ISO 14064 kapsamındadır.")]),
            new ThrowingComposer());

        var answer = await answerer.AnswerAsync("ISO 14064 nedir?", CancellationToken.None);

        Assert.Equal(FixedAnswers.ModelFailed, answer.Text);
        Assert.Equal("carbonit", Assert.Single(answer.Sources).Code);
    }

    private sealed class FixedSearch : IChunkSearch
    {
        private readonly IReadOnlyList<Passage> _passages;

        public FixedSearch(IReadOnlyList<Passage> passages)
        {
            _passages = passages;
        }

        public int Calls { get; private set; }

        public Task<IReadOnlyList<Passage>> SearchAsync(string question, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(_passages);
        }
    }

    private static DeskAnswerer Answerer(IChunkSearch search, IAnswerComposer composer, IApprovedIncentiveCard? card = null)
    {
        return new DeskAnswerer(search, composer, card ?? new NoCard());
    }

    private sealed class NoCard : IApprovedIncentiveCard
    {
        public Task<ApprovedIncentiveCard?> GetAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<ApprovedIncentiveCard?>(null);
        }
    }

    private sealed class FixedCard : IApprovedIncentiveCard
    {
        private readonly ApprovedIncentiveCard _card;

        public FixedCard(string summary)
        {
            _card = new ApprovedIncentiveCard(summary);
        }

        public Task<ApprovedIncentiveCard?> GetAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<ApprovedIncentiveCard?>(_card);
        }
    }

    private sealed class RecordingComposer : IAnswerComposer
    {
        private readonly string _text;

        public RecordingComposer(string text)
        {
            _text = text;
        }

        public int Calls { get; private set; }

        public IReadOnlyList<Passage> Seen { get; private set; } = [];

        public Task<string> ComposeAsync(string question, IReadOnlyList<Passage> passages, CancellationToken cancellationToken)
        {
            Calls++;
            Seen = passages;
            return Task.FromResult(_text);
        }
    }

    private sealed class ThrowingComposer : IAnswerComposer
    {
        public Task<string> ComposeAsync(string question, IReadOnlyList<Passage> passages, CancellationToken cancellationToken)
        {
            throw new AnswerGenerationException();
        }
    }
}
