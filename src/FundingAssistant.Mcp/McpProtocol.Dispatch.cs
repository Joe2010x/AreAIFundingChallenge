using System.Text.Json.Nodes;
using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Services;
using FundingAssistant.Core.Tools;

namespace FundingAssistant.Mcp;

public partial class McpProtocol
{
    private async Task<string> DispatchAsync(string name, JsonObject args)
    {
        var profile = BuildProfile(args);

        switch (name)
        {
            case "funding_overview":
                return Json(_tools.GetOverview());

            case "funding_source_status":
                return Json(await _tools.GetSourceStatusAsync());

            case "are_context":
                return Json(await _tools.GetAreContextAsync());

            case "scb_list_businesses":
            {
                var result = await _tools.ListBusinessesAsync();
                return Json(new
                {
                    dataSource = result.DataSource,
                    warning = result.Warning,
                    count = result.Workplaces.Count,
                    businesses = result.Workplaces.Select(w => new
                    {
                        orgNumber = w.BusinessOrgNumber,
                        companyName = w.CompanyName,
                        municipalityCode = w.MunicipalityCode,
                        sniCode = w.SniCode,
                        industry = FundingTools.IndustryFromSni(w.SniCode),
                        address = w.Address,
                        employees = w.Employees
                    })
                });
            }

            case "funding_history":
                return Json(_tools.GetFundingHistory(args["orgNumber"]?.ToString() ?? ""));

            case "funding_search":
                return Json(_tools.SearchFundingHistory(
                    args["query"]?.ToString(),
                    args["year"]?.GetValue<int>()));

            case "funding_opportunities":
                return Json(_tools.ListOpportunities(
                    ParseEnum<FundingType>(args["fundingType"]?.ToString()),
                    ParseEnum<OpportunityStatus>(args["status"]?.ToString()),
                    args["industry"]?.ToString()));

            case "funding_roadmap":
            {
                var orgNumber = args["orgNumber"]?.ToString();
                var roadmap = string.IsNullOrWhiteSpace(orgNumber)
                    ? _tools.BuildRoadmap(profile)
                    : _tools.BuildRoadmapForOrgNumber(orgNumber);

                return Json(RoadmapPayload(roadmap));
            }

            case "funding_explain":
            {
                var opportunityId = args["opportunityId"]?.ToString() ?? "";
                var response = await _tools.ExplainAsync(profile, opportunityId);
                return Json(new
                {
                    opportunityId,
                    text = response.Text,
                    source = response.Source,
                    model = response.Model,
                    disclaimer = RoadmapBuilder.Disclaimer
                });
            }

            case "funding_draft_application":
            {
                var opportunityId = args["opportunityId"]?.ToString() ?? "";
                var response = await _tools.DraftApplicationAsync(profile, opportunityId);
                return Json(new
                {
                    opportunityId,
                    text = response.Text,
                    source = response.Source,
                    model = response.Model,
                    disclaimer = RoadmapBuilder.Disclaimer
                });
            }

            default:
                return Json(new { error = $"Unknown tool: {name}" });
        }
    }

    private static Profile BuildProfile(JsonObject args) => new()
    {
        Id = args["profileId"]?.ToString() ?? "mcp-profile",
        OrgNumber = args["orgNumber"]?.ToString(),
        CompanyName = args["companyName"]?.ToString() ?? "",
        Location = args["location"]?.ToString() ?? "Åre",
        Industry = args["industry"]?.ToString() ?? "",
        Employees = args["employees"]?.GetValue<int>(),
        TurnoverSek = args["turnoverSek"]?.GetValue<decimal>(),
        FundingPurpose = args["fundingPurpose"]?.ToString() ?? "",
        ProjectDescription = args["projectDescription"]?.ToString() ?? ""
    };

    private static object RoadmapPayload(Roadmap roadmap) => new
    {
        profile = roadmap.Profile,
        pastGrants = roadmap.PastGrants,
        availableNow = roadmap.AvailableNow.Select(i => new
        {
            opportunityId = i.Opportunity.Id,
            name = i.Opportunity.Name,
            provider = i.Opportunity.Provider,
            fundingType = i.Opportunity.FundingType,
            officialUrl = i.Opportunity.OfficialUrl,
            lastVerified = i.Opportunity.LastVerified,
            score = i.Match.Score,
            status = i.Match.Status,
            eligibility = i.Match.Eligibility,
            rules = i.Match.Rules
        }),
        deadlines = roadmap.Deadlines,
        possiblyMissed = roadmap.PossiblyMissed,
        today = roadmap.Today,
        disclaimer = roadmap.Disclaimer
    };

    private static TEnum? ParseEnum<TEnum>(string? value) where TEnum : struct, Enum =>
        value is null || !Enum.TryParse<TEnum>(value, true, out var parsed) ? null : parsed;
}
