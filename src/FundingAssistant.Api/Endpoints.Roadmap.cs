using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Services;
using FundingAssistant.Core.Tools;

namespace FundingAssistant.Api;

public static class RoadmapEndpoints
{
    public static void MapRoadmap(this WebApplication app)
    {
        // "No questionnaire" path: a roadmap from an organisation number alone.
        app.MapGet("/api/roadmap/{orgNumber}", (string orgNumber, FundingTools tools) =>
        {
            var roadmap = tools.BuildRoadmapForOrgNumber(orgNumber);
            return Results.Ok(roadmap);
        });

        // The opt-in path: a roadmap for a profile described in prose.
        app.MapPost("/api/roadmap", (Profile profile, FundingTools tools) =>
        {
            var roadmap = tools.BuildRoadmap(profile);
            return Results.Ok(roadmap);
        });

        // All roadmaps for the Åre register (what the dashboard shows).
        app.MapGet("/api/roadmaps", async (FundingTools tools, CancellationToken ct) =>
        {
            var scb = await tools.ListBusinessesAsync(ct);

            var roadmaps = scb.Workplaces
                .GroupBy(w => w.BusinessOrgNumber)
                .Select(g =>
                {
                    var roadmap = tools.BuildRoadmapForOrgNumber(g.Key);

                    return new
                    {
                        orgNumber = g.Key,
                        companyName = g.First().CompanyName,
                        industry = FundingTools.IndustryFromSni(g.First().SniCode),
                        employees = g.First().Employees,
                        availableNow = roadmap.AvailableNow.Count,
                        closingSoon = roadmap.Deadlines.Count,
                        topMatch = roadmap.AvailableNow
                            .OrderByDescending(i => i.Match.Score)
                            .Select(i => new { i.Opportunity.Name, i.Match.Score, i.Match.Eligibility })
                            .FirstOrDefault()
                    };
                })
                .OrderByDescending(r => r.availableNow)
                .ToList();

            return Results.Ok(new
            {
                dataSource = scb.DataSource,
                warning = scb.Warning,
                count = roadmaps.Count,
                roadmapCount = roadmaps.Count,
                roadmaps,
                disclaimer = RoadmapBuilder.Disclaimer
            });
        });
    }
}
