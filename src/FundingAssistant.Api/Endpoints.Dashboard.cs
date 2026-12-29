using FundingAssistant.Core.Tools;

namespace FundingAssistant.Api;

public static class DashboardEndpoints
{
    public static void MapDashboard(this WebApplication app)
    {
        app.MapGet("/api/dashboard/overview", (FundingTools tools) => Results.Ok(tools.GetOverview()));
    }
}
