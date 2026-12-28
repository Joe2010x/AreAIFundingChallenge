using FundingAssistant.Core.Data;
using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Matching;

namespace FundingAssistant.Core.Services;

/// <summary>
/// Builds the funding roadmap for one business — the product's core output.
/// Everything is derived from existing data; no questionnaire is required.
/// </summary>
public static class RoadmapBuilder
{
    public static string Disclaimer =>
        "Guidance only — not an official funding decision. Always verify eligibility, deadlines and open/closed status with the funding provider.";

    public static Roadmap Build(Profile profile, FundingStore store, DateOnly today)
    {
        var matches = store.Opportunities
            .Select(o => MatchEvaluator.Evaluate(profile, o, today))
            .OrderByDescending(m => m.Score)
            .ToList();

        var opportunityById = store.Opportunities.ToDictionary(o => o.Id);
        var records = store.RecordsFor(profile.OrgNumber ?? "").ToList();
        var history = store.RecordsFor(profile.OrgNumber ?? "").ToList();

        return new Roadmap
        {
            Profile = profile,
            PastGrants = history,
            AvailableNow = matches
                .Where(m => m.Status is OpportunityStatus.Open or OpportunityStatus.ClosingSoon)
                // A hard FAIL means the business is disqualified — it is not "available".
                .Where(m => m.Eligibility != EligibilityResult.Fail)
                .Select(m => new RoadmapItem
                {
                    Opportunity = opportunityById[m.OpportunityId],
                    Match = m
                })
                .ToList(),
            Deadlines = matches
                .Where(m => m.Status == OpportunityStatus.ClosingSoon)
                .Where(m => m.Eligibility != EligibilityResult.Fail)
                .Select(m => new DeadlineItem
                {
                    OpportunityId = m.OpportunityId,
                    Name = opportunityById[m.OpportunityId].Name,
                    Provider = opportunityById[m.OpportunityId].Provider,
                    Deadline = opportunityById[m.OpportunityId].Deadline!.Value,
                    OfficialUrl = opportunityById[m.OpportunityId].OfficialUrl
                })
                .OrderBy(d => d.Deadline)
                .ToList(),
            PossiblyMissed = PossiblyMissed(profile, store),
            GeneratedAtUtc = DateTime.UtcNow,
            Today = today,
            Disclaimer = Disclaimer
        };
    }

    /// <summary>
    /// "Possibly missed": funding types in this region that the business does not appear
    /// to have received in its history but which it is not disqualified from.
    /// Absence of a record is not evidence of never having used it — the prose says so.
    /// </summary>
    private static List<PossiblyMissedItem> PossiblyMissed(Profile profile, FundingStore store)
    {
        var records = store.RecordsFor(profile.OrgNumber ?? "").ToList();
        if (records.Count == 0) return new();

        var usedTypes = records.Select(r => r.SupportType).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return store.Opportunities
            .Where(o => o.FundingType != FundingType.TaxRelief)
            .Where(o => !usedTypes.Contains(o.Name))
            .Select(o => new PossiblyMissedItem
            {
                OpportunityId = o.Id,
                Name = o.Name,
                Provider = o.Provider,
                Reason = "No confirmed record of this type found; absence does not prove it was never used.",
                OfficialUrl = o.OfficialUrl
            })
            .Take(5)
            .ToList();
    }
}

public class Roadmap
{
    public Profile Profile { get; set; } = new();
    public List<FundingRecord> PastGrants { get; set; } = new();
    public List<RoadmapItem> AvailableNow { get; set; } = new();
    public List<DeadlineItem> Deadlines { get; set; } = new();
    public List<PossiblyMissedItem> PossiblyMissed { get; set; } = new();
    public DateTime GeneratedAtUtc { get; set; }
    public DateOnly Today { get; set; }
    public string Disclaimer { get; set; } = "";
}

public class RoadmapItem
{
    public FundingOpportunity Opportunity { get; set; } = new();
    public Match Match { get; set; } = new();
}

public class DeadlineItem
{
    public string OpportunityId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Provider { get; set; } = "";
    public DateOnly Deadline { get; set; }
    public string OfficialUrl { get; set; } = "";
}

public class PossiblyMissedItem
{
    public string OpportunityId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Provider { get; set; } = "";
    public string Reason { get; set; } = "";
    public string OfficialUrl { get; set; } = "";
}
