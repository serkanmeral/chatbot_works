using System.Text.RegularExpressions;
using CarbonIT.Helpdesk.Application.Incentives;
using CarbonIT.Helpdesk.Domain.Answering;

namespace CarbonIT.Helpdesk.Application.Answering;

public sealed record Passage(string SourceCode, string Body);

public sealed record CitedSource(string Code, string Title);

public sealed record DeskAnswer(
    string Scope,
    string Topic,
    string Text,
    IReadOnlyList<CitedSource> Sources);

public interface IChunkSearch
{
    Task<IReadOnlyList<Passage>> SearchAsync(string question, CancellationToken cancellationToken);
}

public interface IAnswerComposer
{
    Task<string> ComposeAsync(string question, IReadOnlyList<Passage> passages, CancellationToken cancellationToken);
}

public interface IDeskAnswerer
{
    Task<DeskAnswer> AnswerAsync(string question, CancellationToken cancellationToken);
}

public sealed class AnswerGenerationException : Exception
{
    public AnswerGenerationException()
        : base("Cevap oluşturulamadı.")
    {
    }
}

public static class SourceTitles
{
    public static string For(string code)
    {
        return code switch
        {
            "tanitim" => "Tanıtım dokümanı",
            "cagri-2026-01" => "2026 çağrısı",
            "sektor-tablosu" => "Uygun bulunmayan sektörler",
            "degerlendirme-kriterleri" => "Birinci aşama kriterleri",
            "proje-kontrol" => "Proje kontrol tablosu",
            "kosgeb-yesil-sanayi" => "Yeşil Sanayi Destek Programı",
            "carbonit" => "CarbonIT",
            "ankarabt" => "AnkaraBT",
            _ => code,
        };
    }
}

public static class QuestionSignals
{
    public static bool AsksForPrice(string question)
    {
        return Has(question, "fiyat", "ücret");
    }

    public static bool AsksForRate(string question)
    {
        return Has(
                question,
                "oran",
                "limit",
                "yüzde",
                "son başvuru",
                "tutar",
                "kaç tl",
                "kaç lira",
                "son tarih",
                "ne kadar destek",
                "ne kadar teşvik")
            || HasBounded(question, "son gün");
    }

    public static bool AsksForRuling(string question)
    {
        return Has(question, "firmamız", "firmam", "şirketimiz", "bizim firma", "miyiz", "muyuz");
    }

    public static bool AsksForPreApplicationDate(string question)
    {
        return Has(question, "ne zaman") && Has(question, "ön kayıt", "ön başvuru");
    }

    public static bool AsksForProduct(string question)
    {
        return Has(question, "carbonit", "iso", "skdm", "cbam", "standart", "paket");
    }

    public static string TopicFor(string question, bool hasPassage)
    {
        if (AsksForRate(question))
        {
            return TopicLabel.Rate;
        }

        if (Has(question, "başvuru"))
        {
            return TopicLabel.ApplicationSteps;
        }

        if (Has(question, "koşul", "kimler", "uygun"))
        {
            return TopicLabel.Conditions;
        }

        if (Has(question, "ölçüm", "süreç"))
        {
            return TopicLabel.Measurement;
        }

        if (AsksForProduct(question))
        {
            return TopicLabel.Product;
        }

        return hasPassage ? TopicLabel.Other : TopicLabel.OutOfScope;
    }

    private static bool Has(string question, params string[] words)
    {
        return words.Any(word => question.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasBounded(string question, string phrase)
    {
        return Regex.IsMatch(
            question,
            $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(phrase)}(?![\p{{L}}\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}

public sealed class PassageAnswerComposer : IAnswerComposer
{
    public Task<string> ComposeAsync(string question, IReadOnlyList<Passage> passages, CancellationToken cancellationToken)
    {
        var text = string.Join("\n", passages.Select(passage => passage.Body.Trim()));
        return Task.FromResult(text);
    }
}

public sealed class DeskAnswerer : IDeskAnswerer
{
    private readonly IChunkSearch _search;
    private readonly IAnswerComposer _composer;
    private readonly IApprovedIncentiveCard _card;

    public DeskAnswerer(IChunkSearch search, IAnswerComposer composer, IApprovedIncentiveCard card)
    {
        _search = search;
        _composer = composer;
        _card = card;
    }

    public async Task<DeskAnswer> AnswerAsync(string question, CancellationToken cancellationToken)
    {
        if (QuestionSignals.AsksForPrice(question))
        {
            return Refuse(TopicLabel.Rate, FixedAnswers.RateWithheld);
        }

        if (QuestionSignals.AsksForRuling(question))
        {
            return Refuse(TopicLabel.Conditions, FixedAnswers.NoRuling);
        }

        if (QuestionSignals.AsksForRate(question))
        {
            var card = await _card.GetAsync(cancellationToken);
            if (card is null || string.IsNullOrWhiteSpace(card.Summary))
            {
                return Refuse(TopicLabel.Rate, FixedAnswers.RateWithheld);
            }

            return new DeskAnswer(
                AnswerScope.Grounded,
                TopicLabel.Rate,
                card.Summary,
                [
                    new CitedSource(IncentiveSourceCodes.Program, SourceTitles.For(IncentiveSourceCodes.Program)),
                    new CitedSource(IncentiveSourceCodes.Call, SourceTitles.For(IncentiveSourceCodes.Call)),
                ]);
        }

        var found = await _search.SearchAsync(question, cancellationToken);
        var passages = OmitCardFigures(FocusProduct(question, found), QuestionSignals.AsksForPreApplicationDate(question));
        var topic = QuestionSignals.TopicFor(question, passages.Count > 0);
        if (passages.Count == 0)
        {
            return Refuse(topic, FixedAnswers.OutOfScope);
        }

        try
        {
            var text = await _composer.ComposeAsync(question, passages, cancellationToken);
            var sources = passages
                .Select(passage => passage.SourceCode)
                .Distinct(StringComparer.Ordinal)
                .Select(code => new CitedSource(code, SourceTitles.For(code)))
                .ToArray();
            return new DeskAnswer(AnswerScope.Grounded, topic, text, sources);
        }
        catch (AnswerGenerationException)
        {
            var sources = passages
                .Select(passage => passage.SourceCode)
                .Distinct(StringComparer.Ordinal)
                .Select(code => new CitedSource(code, SourceTitles.For(code)))
                .ToArray();
            return new DeskAnswer(AnswerScope.Grounded, topic, FixedAnswers.ModelFailed, sources);
        }
    }

    private static IReadOnlyList<Passage> OmitCardFigures(IReadOnlyList<Passage> passages, bool keepCalendar)
    {
        return passages
            .Select(passage => passage with { Body = CardFigureRedactor.Strip(passage.Body, keepCalendar) })
            .Where(passage => !string.IsNullOrWhiteSpace(passage.Body))
            .ToArray();
    }

    private static IReadOnlyList<Passage> FocusProduct(string question, IReadOnlyList<Passage> passages)
    {
        if (!QuestionSignals.AsksForProduct(question))
        {
            return passages;
        }

        var product = passages.Where(passage => passage.SourceCode == "carbonit").ToArray();
        if (product.Length > 0)
        {
            return product;
        }

        return passages.Where(passage => passage.SourceCode != "ankarabt").ToArray();
    }

    private static DeskAnswer Refuse(string topic, string text)
    {
        return new DeskAnswer(AnswerScope.OutOfScope, topic, text, []);
    }
}
