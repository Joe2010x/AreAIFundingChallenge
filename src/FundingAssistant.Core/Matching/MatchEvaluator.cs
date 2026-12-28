using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Matching;

/// <summary>
/// Computes a 0–100 <b>relevance score</b> and the per-factor breakdown.
///
/// This is NOT a probability of being awarded funding. The UI labels it as a relevance
/// score, and the breakdown exists so the dashboard can show why something matched.
/// </summary>
public static class MatchEvaluator
{
    public static Match Evaluate(Profile profile, FundingOpportunity opportunity, DateOnly today)
    {
        var rules = EligibilityEvaluator.Evaluate(profile, opportunity);
        var breakdown = BuildBreakdown(profile, opportunity);

        var score = Math.Min(100, breakdown.Industry + breakdown.Location + breakdown.Size
                                   + breakdown.Purpose + breakdown.Urgency);

        // A hard FAIL caps the score so a non-eligible item cannot appear as a top match.
        var eligibility = EligibilityEvaluator.Overall(rules);
        if (eligibility == EligibilityResult.Fail) score = Math.Min(score, 25);

        return new Match
        {
            ProfileId = profile.Id,
            OpportunityId = opportunity.Id,
            Score = score,
            Status = OpportunityStatusCalculator.Compute(opportunity, today),
            Eligibility = eligibility,
            Rules = rules.ToList(),
            Breakdown = breakdown,
            EvaluatedAtUtc = DateTime.UtcNow
        };
    }

    private static MatchBreakdown BuildBreakdown(Profile profile, FundingOpportunity opportunity)
    {
        var rules = opportunity.Rules;
        var result = new MatchBreakdown();

        // Industry — 30 pts
        if (rules.Industries is { Count: > 0 })
        {
            result.Industry = EligibilitySynonyms.IndustryMatches(profile.Industry, rules.Industries) ? 30 : 0;
        }
        else
        {
            result.Industry = 15; // no industry constraint = broadly available
        }

        // Location — 25 pts
        if (!string.IsNullOrWhiteSpace(rules.Location))
        {
            result.Location = EligibilitySynonyms.LocationMatches(profile.Location, rules.Location) ? 25 : 0;
        }
        else
        {
            result.Location = 25; // nationally available
        }

        // Size — 15 pts
        result.Size = SizeScore(profile, rules);

        // Purpose — 20 pts
        if (rules.PurposeKeywords is { Count: > 0 })
        {
            var haystack = (profile.FundingPurpose + " " + profile.ProjectDescription).ToLowerInvariant();
            result.Purpose = rules.PurposeKeywords.Any(k => haystack.Contains(k.ToLowerInvariant())) ? 20 : 0;
        }
        else
        {
            result.Purpose = 10;
        }

        // Urgency — 10 pts: open + near deadline = most actionable
        result.Urgency = opportunity.Deadline.HasValue ? 10 : 5;

        return result;
    }

    private static int SizeScore(Profile profile, ObjectRules rules)
    {
        var constrained = rules.MaxEmployees.HasValue || rules.MinEmployees.HasValue
                          || rules.MaxTurnoverSek.HasValue || rules.MinTurnoverSek.HasValue;

        if (!constrained) return 10;

        // Missing data on a constraint we cannot test = no points, and the rule says Unknown.
        if (profile.Employees is null && (rules.MaxEmployees.HasValue || rules.MinEmployees.HasValue)) return 0;
        if (profile.TurnoverSek is null && (rules.MaxTurnoverSek.HasValue || rules.MinTurnoverSek.HasValue)) return 0;

        if (rules.MaxEmployees.HasValue && profile.Employees > rules.MaxEmployees) return 0;
        if (rules.MinEmployees.HasValue && profile.Employees < rules.MinEmployees) return 0;
        if (rules.MaxTurnoverSek.HasValue && profile.TurnoverSek > rules.MaxTurnoverSek) return 0;
        if (rules.MinTurnoverSek.HasValue && profile.TurnoverSek < rules.MinTurnoverSek) return 0;

        return 15;
    }
}
