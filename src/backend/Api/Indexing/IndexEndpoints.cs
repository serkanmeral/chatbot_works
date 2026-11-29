using CarbonIT.Helpdesk.Api.Admin;
using CarbonIT.Helpdesk.Api.Conversations;
using CarbonIT.Helpdesk.Application.Indexing;

namespace CarbonIT.Helpdesk.Api.Indexing;

public static class IndexEndpoints
{
    public static void MapIndexEndpoints(this WebApplication app)
    {
        app.MapPost("/api/index", async (IndexSources command, CancellationToken cancellationToken) =>
        {
            try
            {
                var report = await command.HandleAsync(cancellationToken);
                return Results.Ok(report);
            }
            catch (EmbeddingNotConfiguredException exception)
            {
                return Results.BadRequest(new ErrorResponse(exception.Message));
            }
            catch (FileNotFoundException)
            {
                return Results.BadRequest(new ErrorResponse("Kayıtlı dosya bulunamadı."));
            }
            catch (SourceUnavailableException exception)
            {
                return Results.BadRequest(new ErrorResponse(exception.Message));
            }
        }).RequireAdmin();

        app.MapGet("/api/sources", async (ListSources query, CancellationToken cancellationToken) =>
        {
            var sources = await query.HandleAsync(cancellationToken);
            return Results.Ok(sources);
        }).RequireAdmin();
    }
}
