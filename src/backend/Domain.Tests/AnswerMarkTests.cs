using CarbonIT.Helpdesk.Domain.Answering;
using CarbonIT.Helpdesk.Domain.Conversations;

namespace CarbonIT.Helpdesk.Domain.Tests;

public sealed class AnswerMarkTests
{
    [Fact]
    public void A_like_clears_a_previous_reason()
    {
        var question = Asked();
        question.Rate(AnswerMark.Disliked, AnswerMark.Incomplete);

        question.Rate(AnswerMark.Liked, null);

        Assert.Equal(AnswerMark.Liked, question.Mark);
        Assert.Null(question.Reason);
    }

    [Fact]
    public void A_dislike_keeps_one_of_the_three_reasons()
    {
        var question = Asked();

        question.Rate(AnswerMark.Disliked, "  Eksik kaldı  ");

        Assert.Equal(AnswerMark.Disliked, question.Mark);
        Assert.Equal(AnswerMark.Incomplete, question.Reason);
    }

    [Theory]
    [InlineData(AnswerMark.Disliked, null)]
    [InlineData(AnswerMark.Disliked, "serbest metin")]
    [InlineData(AnswerMark.Liked, AnswerMark.Incomplete)]
    [InlineData("evet", null)]
    public void An_unknown_mark_is_rejected(string? mark, string? reason)
    {
        var question = Asked();

        Assert.Throws<AnswerMarkRejectedException>(() => question.Rate(mark, reason));
        Assert.Null(question.Mark);
    }

    private static Question Asked()
    {
        var conversation = Conversation.Open(
            "Ayşe",
            "Örnek Sanayi",
            "05320000000",
            "ornek@firma.test",
            DateTimeOffset.Parse("2026-11-29T18:00:00Z"));
        var question = conversation.Ask("ISO 14064 nedir?", DateTimeOffset.Parse("2026-11-29T18:01:00Z"));
        question.Close(AnswerScope.Grounded, TopicLabel.Product, "ISO 14064 kapsamındadır.", ["carbonit"]);
        return question;
    }
}