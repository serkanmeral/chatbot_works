using CarbonIT.Helpdesk.Api.Conversations;
using CarbonIT.Helpdesk.Application.Admin;

namespace CarbonIT.Helpdesk.Api.Admin;

public static class AdminEndpoints
{
    public const string CookieName = "helpdesk_admin";

    public static void MapAdminEndpoints(this WebApplication app)
    {
        app.MapPost("/api/admin/session", async (
            SessionRequest request,
            HttpContext http,
            IAdminLogin login,
            IAdminLog log,
            CancellationToken cancellationToken) =>
        {
            var result = login.Try(request.Password, ClientKey(http));
            switch (result)
            {
                case LoginResult.Accepted accepted:
                    await log.WriteAsync(AdminActionName.SessionOpened, cancellationToken);
                    http.Response.Cookies.Append(CookieName, accepted.Token, CookieOptions(http));
                    return Results.Ok(new SessionResponse(true));
                case LoginResult.Locked:
                    await log.WriteAsync(AdminActionName.SessionLocked, cancellationToken);
                    return Results.Json(
                        new ErrorResponse("Çok fazla deneme. 15 dakika sonra yeniden deneyin."),
                        statusCode: StatusCodes.Status429TooManyRequests);
                default:
                    await log.WriteAsync(AdminActionName.SessionRejected, cancellationToken);
                    return Results.Json(new ErrorResponse("Parola kabul edilmedi."), statusCode: StatusCodes.Status401Unauthorized);
            }
        });

        app.MapGet("/api/admin/report", async (string? from, string? to, TopicReport report, CancellationToken cancellationToken) =>
        {
            if (!DateOnly.TryParse(from, out var start) || !DateOnly.TryParse(to, out var end))
            {
                return Results.Ok(TopicReport.Empty());
            }

            var rows = await report.HandleAsync(
                new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
                new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
                cancellationToken);
            return Results.Ok(rows);
        }).RequireAdmin();

        app.MapGet("/api/admin/reactions", async (string? from, string? to, ReactionReport report, CancellationToken cancellationToken) =>
        {
            if (!DateOnly.TryParse(from, out var start) || !DateOnly.TryParse(to, out var end))
            {
                return Results.Ok(Array.Empty<ReactionRow>());
            }

            var rows = await report.HandleAsync(
                new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
                new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
                cancellationToken);
            return Results.Ok(rows.Select(row => new ReactionRow(
                row.Id,
                row.Name,
                row.Company,
                row.Phone,
                row.Email,
                row.Question,
                row.Topic,
                row.Scope,
                row.Mark,
                row.Reason,
                row.Sources,
                row.AskedAt)).ToArray());
        }).RequireAdmin();

        app.MapGet("/api/admin/questions", async (
            string? from,
            string? to,
            string? topic,
            string? scope,
            QuestionSheet sheet,
            CancellationToken cancellationToken) =>
        {
            if (!DateOnly.TryParse(from, out var start) || !DateOnly.TryParse(to, out var end))
            {
                return Results.Ok(Array.Empty<QuestionRow>());
            }

            var rows = await sheet.HandleAsync(
                new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
                new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
                topic,
                scope,
                cancellationToken);
            return Results.Ok(rows.Select(row => new QuestionRow(
                row.Id,
                row.Name,
                row.Company,
                row.Phone,
                row.Email,
                row.Question,
                row.Answer,
                row.Mark,
                row.Reason,
                row.AskedAt)).ToArray());
        }).RequireAdmin();

        app.MapPost("/api/admin/key", async (KeyRequest request, UpdateLlmKey command, CancellationToken cancellationToken) =>
        {
            var result = await command.HandleAsync(request.Value, cancellationToken);
            return result switch
            {
                KeyUpdateResult.Stored stored => Results.Ok(new KeyResponse(true, stored.UpdatedAt)),
                _ => Results.BadRequest(new ErrorResponse("Anahtar gerekli.")),
            };
        }).RequireAdmin();
    }

    public static RouteHandlerBuilder RequireAdmin(this RouteHandlerBuilder builder)
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            var sessions = context.HttpContext.RequestServices.GetRequiredService<IAdminSession>();
            var token = context.HttpContext.Request.Cookies[CookieName];
            if (!sessions.Accepts(token))
            {
                return Results.Json(new ErrorResponse("Oturum gerekli."), statusCode: StatusCodes.Status401Unauthorized);
            }

            return await next(context);
        });
    }

    private static string ClientKey(HttpContext http)
    {
        var forwarded = http.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            return forwarded.Split(',')[0].Trim();
        }

        return http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private static CookieOptions CookieOptions(HttpContext http)
    {
        var proto = http.Request.Headers["X-Forwarded-Proto"].ToString().Split(',')[0].Trim();
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = http.Request.IsHttps || proto.Equals("https", StringComparison.OrdinalIgnoreCase),
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromHours(8),
            Path = "/",
        };
    }
}

public sealed record SessionRequest(string? Password);

public sealed record SessionResponse(bool Accepted);

public sealed record ReactionRow(
    Guid Id,
    string Name,
    string Company,
    string Phone,
    string Email,
    string Question,
    string? Topic,
    string? Scope,
    string Mark,
    string? Reason,
    string Sources,
    DateTimeOffset AskedAt);

public sealed record QuestionRow(
    Guid Id,
    string Name,
    string Company,
    string Phone,
    string Email,
    string Question,
    string? Answer,
    string? Mark,
    string? Reason,
    DateTimeOffset AskedAt);

public sealed record KeyRequest(string? Value);

public sealed record KeyResponse(bool Stored, DateTimeOffset UpdatedAt);
