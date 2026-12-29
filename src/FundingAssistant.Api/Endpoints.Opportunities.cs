using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Matching;
using FundingAssistant.Core.Services;
using FundingAssistant.Core.Tools;

namespace FundingAssistant.Api;

public static class OpportunityEndpoints
{
    public static void MapOpportunities(this WebApplication app)
    {
        app.MapGet("/api/opportunities", (
            FundingType? type, OpportunityStatus? status, string? industry, FundingTools tools) =>
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var items = tools.ListOpportunities(type, status, industry).Select(o => new
            {
                o.Id,
                o.Name,
                o.Provider,
                fundingType = o.FundingType,
                o.Description,
                o.TargetIndustries,
                o.EligibleLocations,
                o.EligibleBusinessSizes,
                o.Deadline,
                status = OpportunityStatusCalculator.Compute(o, today),
                o.AmountMinSek,
                o.AmountMaxSek,
                o.OfficialUrl,
                o.LastVerified,
                o.SourceId
            });

            return Results.Ok(new
            {
                count = items.Count(),
                disclaimer = RoadmapBuilder.Disclaimer,
                opportunities = items
            });
        });

        app.MapGet("/api/opportunities/{id}", (string id, FundingTools tools) =>
        {
            var opportunity = tools.Store.FindOpportunity(id);
            if (opportunity is null) return Results.NotFound(new { error = $"Unknown opportunity: {id}" });

            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            return Results.Ok(new
            {
                opportunity.Id,
                opportunity.Name,
                opportunity.Provider,
                fundingType = opportunity.FundingType,
                opportunity.Description,
                opportunity.TargetIndustries,
                opportunity.EligibleLocations,
                opportunity.EligibleBusinessSizes,
                opportunity.Deadline,
                status = OpportunityStatusCalculator.Compute(opportunity, today),
                opportunity.AmountMinSek,
                opportunity.AmountMaxSek,
                opportunity.OfficialUrl,
                opportunity.LastVerified,
                source = tools.Store.FindSource(opportunity.SourceId),
                rules = opportunity.Rules,
                disclaimer = RoadmapBuilder.Disclaimer
            });
        });
    }
}
