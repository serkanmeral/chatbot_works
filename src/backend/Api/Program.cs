using CarbonIT.Helpdesk.Api.Admin;
using CarbonIT.Helpdesk.Api.Conversations;
using CarbonIT.Helpdesk.Api.Incentives;
using CarbonIT.Helpdesk.Api.Indexing;
using CarbonIT.Helpdesk.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.MapGet("/health", () => Results.Ok(new HealthResponse("ok")));

if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Helpdesk")))
{
    app.MapConversationEndpoints();
    app.MapIndexEndpoints();
    app.MapIncentiveCardEndpoints();
    app.MapAdminEndpoints();
}

app.Run();

public sealed record HealthResponse(string Status);

public partial class Program;
