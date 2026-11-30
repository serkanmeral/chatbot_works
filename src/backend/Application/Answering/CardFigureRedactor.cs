using System.Text.RegularExpressions;

namespace CarbonIT.Helpdesk.Application.Answering;

public static partial class CardFigureRedactor
{
    public static string Strip(string body)
    {
        return Strip(body, keepCalendar: false);
    }

    public static string Strip(string body, bool keepCalendar)
    {
        var text = PercentPattern().Replace(body, "");
        text = MoneyPattern().Replace(text, "");
        if (!keepCalendar)
        {
            text = NumericDatePattern().Replace(text, "");
            text = MonthDatePattern().Replace(text, "");
            text = ClockPattern().Replace(text, "");
        }

        return WhitespacePattern().Replace(text, " ").Trim();
    }

    public static bool HasCalendar(string body)
    {
        return MonthDatePattern().IsMatch(body) || NumericDatePattern().IsMatch(body);
    }

    [GeneratedRegex(@"%\s*\d{1,3}", RegexOptions.CultureInvariant)]
    private static partial Regex PercentPattern();

    [GeneratedRegex(@"\d{1,3}(?:\.\d{3})+\s*TL", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MoneyPattern();

    [GeneratedRegex(@"\d{2}\.\d{2}\.\d{4}", RegexOptions.CultureInvariant)]
    private static partial Regex NumericDatePattern();

    [GeneratedRegex(
        @"\d{1,2}\s+(?:Ocak|Şubat|Mart|Nisan|Mayıs|Haziran|Temmuz|Ağustos|Eylül|Ekim|Kasım|Aralık)\s+\d{4}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MonthDatePattern();

    [GeneratedRegex(@"\d{2}:\d{2}:\d{2}", RegexOptions.CultureInvariant)]
    private static partial Regex ClockPattern();

    [GeneratedRegex(@"[ \t]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespacePattern();
}
