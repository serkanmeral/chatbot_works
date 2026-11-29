using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CarbonIT.Helpdesk.Application;
using CarbonIT.Helpdesk.Application.Admin;
using Microsoft.Extensions.Configuration;

namespace CarbonIT.Helpdesk.Infrastructure.Admin;

public sealed class AdminSession : IAdminSession
{
    private readonly IConfiguration _configuration;
    private readonly IClock _clock;

    public AdminSession(IConfiguration configuration, IClock clock)
    {
        _configuration = configuration;
        _clock = clock;
    }

    public string Issue()
    {
        var expires = _clock.UtcNow.AddHours(8).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        return expires + "." + Sign(expires);
    }

    public bool Accepts(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var parts = token.Split('.');
        if (parts.Length != 2 || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var expires))
        {
            return false;
        }

        var actual = Encoding.UTF8.GetBytes(parts[1]);
        var expected = Encoding.UTF8.GetBytes(Sign(parts[0]));
        if (actual.Length != expected.Length || !CryptographicOperations.FixedTimeEquals(actual, expected))
        {
            return false;
        }

        return DateTimeOffset.FromUnixTimeSeconds(expires) > _clock.UtcNow;
    }

    private string Sign(string payload)
    {
        var key = Encoding.UTF8.GetBytes(_configuration["ADMIN_PASSWORD"] ?? "");
        var hash = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}

public sealed class AdminLogin : IAdminLogin
{
    private readonly IConfiguration _configuration;
    private readonly IAdminSession _sessions;
    private readonly IClock _clock;
    private readonly Dictionary<string, Attempt> _attempts = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public AdminLogin(IConfiguration configuration, IAdminSession sessions, IClock clock)
    {
        _configuration = configuration;
        _sessions = sessions;
        _clock = clock;
    }

    public LoginResult Try(string? password, string clientKey)
    {
        lock (_gate)
        {
            if (_attempts.TryGetValue(clientKey, out var current) && current.LockedUntil > _clock.UtcNow)
            {
                return new LoginResult.Locked();
            }

            if (Matches(password))
            {
                _attempts.Remove(clientKey);
                return new LoginResult.Accepted(_sessions.Issue());
            }

            var expired = current is not null && current.LockedUntil > DateTimeOffset.MinValue && current.LockedUntil <= _clock.UtcNow;
            var count = current is null || expired ? 1 : current.Count + 1;
            var lockedUntil = count >= 5 ? _clock.UtcNow.AddMinutes(15) : DateTimeOffset.MinValue;
            _attempts[clientKey] = new Attempt(count, lockedUntil);
            return count >= 5 ? new LoginResult.Locked() : new LoginResult.Rejected();
        }
    }

    private bool Matches(string? password)
    {
        var configured = _configuration["ADMIN_PASSWORD"] ?? "";
        if (configured.Length == 0)
        {
            return false;
        }

        var actual = SHA256.HashData(Encoding.UTF8.GetBytes(password ?? ""));
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(configured));
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private sealed record Attempt(int Count, DateTimeOffset LockedUntil);
}
