namespace CarbonIT.Helpdesk.Domain.Conversations;

public static class AnswerMark
{
    public const string Liked = "Beğenildi";

    public const string Disliked = "Beğenilmedi";

    public const string Incomplete = "Eksik kaldı";

    public const string WrongSource = "Kaynak uymadı";

    public const string OffTopic = "Konu dışı sayıldı";

    public static readonly string[] Reasons = [Incomplete, WrongSource, OffTopic];

    public static (string Mark, string? Reason) Parse(string? mark, string? reason)
    {
        var cleanReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (mark == Liked)
        {
            if (cleanReason is not null)
            {
                throw new AnswerMarkRejectedException();
            }

            return (Liked, null);
        }

        if (mark == Disliked)
        {
            if (cleanReason is null || !Reasons.Contains(cleanReason, StringComparer.Ordinal))
            {
                throw new AnswerMarkRejectedException();
            }

            return (Disliked, cleanReason);
        }

        throw new AnswerMarkRejectedException();
    }
}

public sealed class AnswerMarkRejectedException : Exception;
