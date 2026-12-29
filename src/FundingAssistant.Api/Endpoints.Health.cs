using FundingAssistant.Core.Integrations;
using FundingAssistant.Core.Tools;

namespace FundingAssistant.Api;

public static class HealthEndpoints
{
    public static void MapHealth(this WebApplication app)
    {
        app.MapGet("/api/health", (FundingTools tools, AiClient ai, IConfiguration cfg) =>
        {
            var sources = tools.GetSourceStatus();

            return Results.Ok(new
            {
                status = "ok",
                businesses = tools.Store.Businesses.Count,
                workplaces = tools.Store.Workplaces.Count,
                fundingRecords = tools.Store.FundingRecords.Count,
                opportunities = tools.Store.Opportunities.Count,
                scbMode = cfg["SCB_MODE"] ?? "auto",
                aiConfigured = ai.Available,
                aiModel = ai.Model,
                // The "what is missing" report: live / fallback / degraded / unavailable.
                sources,
                missing = sources
                    .Where(s => !s.IsLive)
                    .Select(s => new { s.Key, s.Name, s.State, s.RequiredEnvVar, s.Message })
            });
        });

        // Dedicated endpoint the UI calls to render the "data sources" banner.
        app.MapGet("/api/status/sources", (FundingTools tools) => Results.Ok(new
        {
            sources = tools.GetSourceStatus()
        }));
    }
}
