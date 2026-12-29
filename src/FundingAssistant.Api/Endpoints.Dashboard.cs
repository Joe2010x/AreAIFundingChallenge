using FundingAssistant.Core.Tools;

namespace FundingAssistant.Api;

public static class DashboardEndpoints
{
    public static void MapDashboard(this WebApplication app)
    {
        app.MapGet("/api/dashboard/overview", (FundingTools tools) => Results.Ok(tools.GetOverview()));

        // Live Åre context: SCB BAS employment + Kolada unemployment. Fields are nullable —
        // a missing answer is shown as absent, never invented.
        app.MapGet("/api/dashboard/context", async (FundingTools tools, CancellationToken ct) =>
            Results.Ok(await tools.GetAreContextAsync(ct)));
    }
}
