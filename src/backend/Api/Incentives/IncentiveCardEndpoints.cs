using CarbonIT.Helpdesk.Api.Admin;
using CarbonIT.Helpdesk.Api.Conversations;
using CarbonIT.Helpdesk.Application.Indexing;
using CarbonIT.Helpdesk.Application.Incentives;
using CarbonIT.Helpdesk.Domain.Incentives;

namespace CarbonIT.Helpdesk.Api.Incentives;

public static class IncentiveCardEndpoints
{
    public static void MapIncentiveCardEndpoints(this WebApplication app)
    {
        app.MapGet("/api/incentive-card", async (IIncentiveCardRepository repository, CancellationToken cancellationToken) =>
        {
            var card = await repository.GetAsync(cancellationToken);
            return Results.Ok(RefreshIncentiveCard.ToStatus(card));
        }).RequireAdmin();

        app.MapPost("/api/incentive-card", async (RefreshIncentiveCard command, CancellationToken cancellationToken) =>
        {
            try
            {
                var status = await command.HandleAsync(cancellationToken);
                return Results.Ok(status);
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

        app.MapPost("/api/incentive-card/approval", async (ApproveIncentiveCard command, CancellationToken cancellationToken) =>
        {
            try
            {
                var status = await command.HandleAsync(cancellationToken);
                return status is null
                    ? Results.NotFound(new ErrorResponse("Teşvik kartı yok."))
                    : Results.Ok(status);
            }
            catch (IncentiveCardNotApprovableException exception)
            {
                return Results.BadRequest(new ErrorResponse(exception.Message));
            }
        }).RequireAdmin();
    }
}
