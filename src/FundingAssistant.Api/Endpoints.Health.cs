using FundingAssistant.Core.Integrations;
using FundingAssistant.Core.Tools;

namespace FundingAssistant.Api;

public static class HealthEndpoints
{
    public static void MapHealth(this WebApplication app)
    {
        app.MapGet("/api/health", (FundingTools tools, AiClient ai, IConfiguration cfg) => Results.Ok(new
        {
            status = "ok",
            businesses = tools.Store.Businesses.Count,
            workplaces = tools.Store.Workplaces.Count,
            fundingRecords = tools.Store.FundingRecords.Count,
            opportunities = tools.Store.Opportunities.Count,
            scbMode = cfg["SCB_MODE"] ?? "auto",
            aiConfigured = ai.Available,
            aiModel = ai.Model
        }));
    }
}
