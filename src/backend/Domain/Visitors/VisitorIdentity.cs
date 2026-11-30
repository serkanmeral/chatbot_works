namespace CarbonIT.Helpdesk.Domain.Visitors;

public sealed record VisitorIdentity
{
    public string Name { get; }

    public string Company { get; }

    public string Phone { get; }

    public string Email { get; }

    private VisitorIdentity(string name, string company, string phone, string email)
    {
        Name = name;
        Company = company;
        Phone = phone;
        Email = email;
    }

    public static VisitorIdentity Create(string? name, string? company, string? phone, string? email)
    {
        try
        {
            return new VisitorIdentity(
                VisitorName.Create(name).Value,
                CompanyName(company),
                PhoneNumber(phone),
                EmailAddress(email));
        }
        catch (VisitorNameRequiredException)
        {
            throw new VisitorIdentityRejectedException();
        }
    }

    private static string CompanyName(string? raw)
    {
        var trimmed = raw?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            throw new VisitorIdentityRejectedException();
        }

        return trimmed;
    }

    private static string PhoneNumber(string? raw)
    {
        var trimmed = raw?.Trim() ?? "";
        var cleaned = new string(trimmed.Where(character => character is not ' ' and not '(' and not ')' and not '-' and not '.').ToArray());
        var digits = cleaned.StartsWith('+') ? cleaned[1..] : cleaned;
        if (digits.Length is < 10 or > 15 || digits.Any(character => !char.IsAsciiDigit(character)))
        {
            throw new VisitorIdentityRejectedException();
        }

        return cleaned;
    }

    private static string EmailAddress(string? raw)
    {
        var trimmed = raw?.Trim() ?? "";
        var at = trimmed.IndexOf('@');
        var domain = at >= 0 ? trimmed[(at + 1)..] : "";
        if (trimmed.Length == 0
            || trimmed.Any(char.IsWhiteSpace)
            || at <= 0
            || at != trimmed.LastIndexOf('@')
            || !domain.Contains('.')
            || domain.StartsWith('.')
            || domain.EndsWith('.'))
        {
            throw new VisitorIdentityRejectedException();
        }

        return trimmed;
    }
}

public sealed class VisitorIdentityRejectedException : Exception;
