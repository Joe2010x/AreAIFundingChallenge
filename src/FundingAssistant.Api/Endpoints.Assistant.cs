using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Services;
using FundingAssistant.Core.Tools;

namespace FundingAssistant.Api;

public static class AssistantEndpoints
{
    public static void MapAssistant(this WebApplication app)
    {
        // Explain why an opportunity matches a profile (AI when configured, template otherwise).
        app.MapPost("/api/assistant/explain", async (
            ExplainRequest req, FundingTools tools, CancellationToken ct) =>
        {
            try
            {
                var response = await tools.ExplainAsync(req.Profile, req.OpportunityId, ct);
                return Results.Ok(new
                {
                    opportunityId = req.OpportunityId,
                    text = response.Text,
                    source = response.Source,
                    model = response.Model,
                    disclaimer = RoadmapBuilder.Disclaimer
                });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        // Draft an application (AI when configured, template otherwise).
        app.MapPost("/api/assistant/draft", async (
            ExplainRequest req, FundingTools tools, CancellationToken ct) =>
        {
            try
            {
                var response = await tools.DraftApplicationAsync(req.Profile, req.OpportunityId, ct);
                return Results.Ok(new
                {
                    opportunityId = req.OpportunityId,
                    text = response.Text,
                    source = response.Source,
                    model = response.Model,
                    disclaimer = RoadmapBuilder.Disclaimer
                });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });
    }
}

public class ExplainRequest
{
    public Profile Profile { get; set; } = new();
    public string OpportunityId { get; set; } = "";
}
