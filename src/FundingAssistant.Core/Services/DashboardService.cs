using FundingAssistant.Core.Data;
using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Services;

/// <summary>
/// The Åre Business Funding Overview. Every number is computed from the seed data —
/// nothing is invented on a slide.
/// </summary>
public static class DashboardService
{
    public static Overview Build(FundingStore store)
    {
        var confirmed2025 = store.RecordsForYear(2025)
            .Where(r => r.Confidence == Confidence.Confirmed)
            .ToList();

        var unverified = store.Seed.FundingRecords
            .Count(r => r.Confidence == Confidence.Unverified);

        var bySupport = confirmed2025
            .GroupBy(r => r.SupportType)
            .Select(g => new SupportBreakdown
            {
                SupportType = g.Key,
                Count = g.Count(),
                TotalSek = g.Sum(r => r.AmountSek ?? 0)
            })
            .OrderByDescending(g => g.TotalSek)
            .ToList();

        return new Overview
        {
            MunicipalityCode = "2321",
            MunicipalityName = "Åre",
            BusinessCount = store.Businesses.Count,
            WorkplaceCount = store.Workplaces.Count,
            ConfirmedSupport2025Sek = FundingStore.ConfirmedSupport2025Sek,
            ConfirmedSupport2025AwardDecisions = FundingStore.ConfirmedSupport2025AwardDecisions,
            PublishedIndividualDecisions = confirmed2025.Count,
            UnverifiedCases = unverified,
            OpportunitiesOpen = store.Opportunities.Count(o =>
                o.Deadline is null || o.Deadline.Value >= DateOnly.FromDateTime(DateTime.UtcNow)),
            SupportBreakdown = bySupport,
            AsOf = new DateOnly(2026, 12, 28),
            SourceNote = "Aggregate from Region Jämtland Härjedalen's 2025 follow-up report. Includes more than investment grants. " +
                         "The individual decisions below are a verified but incomplete sample; approved sums are not confirmed payments.",
            Disclaimer = RoadmapBuilder.Disclaimer
        };
    }
}

public class Overview
{
    public string MunicipalityCode { get; set; } = "2321";
    public string MunicipalityName { get; set; } = "Åre";
    public int BusinessCount { get; set; }
    public int WorkplaceCount { get; set; }
    public decimal ConfirmedSupport2025Sek { get; set; }
    public int ConfirmedSupport2025AwardDecisions { get; set; }
    public int PublishedIndividualDecisions { get; set; }
    public int UnverifiedCases { get; set; }
    public int OpportunitiesOpen { get; set; }
    public List<SupportBreakdown> SupportBreakdown { get; set; } = new();
    public DateOnly AsOf { get; set; }
    public string SourceNote { get; set; } = "";
    public string Disclaimer { get; set; } = "";
}

public class SupportBreakdown
{
    public string SupportType { get; set; } = "";
    public int Count { get; set; }
    public decimal TotalSek { get; set; }
}
