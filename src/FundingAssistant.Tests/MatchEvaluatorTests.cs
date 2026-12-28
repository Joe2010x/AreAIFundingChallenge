using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Matching;
using Xunit;

namespace FundingAssistant.Tests;

public class MatchEvaluatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);

    private static Profile Hotel() => new()
    {
        Id = "p1",
        CompanyName = "Åre Alpin Lodge AB",
        Location = "Åre",
        Industry = "hospitality",
        Employees = 8,
        FundingPurpose = "energy efficiency investment",
        ProjectDescription = "Install energy-efficient heating and expand for summer guests."
    };

    private static FundingOpportunity EnergyGrant() => new()
    {
        Id = "opp-energy",
        Name = "Energy efficiency support",
        Deadline = Today.AddDays(90),
        LastVerified = Today,
        Rules = new ObjectRules
        {
            Location = "Sweden",
            Industries = new List<string> { "tourism", "hospitality" },
            MaxEmployees = 50,
            PurposeKeywords = new List<string> { "energy efficiency", "heating" }
        }
    };

    [Fact]
    public void A_matching_hotel_scores_high()
    {
        var match = MatchEvaluator.Evaluate(Hotel(), EnergyGrant(), Today);

        Assert.True(match.Score >= 80, $"expected a high relevance score, got {match.Score}");
        Assert.Equal(EligibilityResult.Pass, match.Eligibility);
    }

    [Fact]
    public void Score_breakdown_sums_to_the_score()
    {
        var match = MatchEvaluator.Evaluate(Hotel(), EnergyGrant(), Today);
        var b = match.Breakdown;

        Assert.Equal(match.Score, b.Industry + b.Location + b.Size + b.Purpose + b.Urgency);
    }

    [Fact]
    public void A_hard_fail_caps_the_score_so_it_cannot_top_the_list()
    {
        var profile = Hotel();
        profile.Industry = "manufacturing";

        var opp = new FundingOpportunity
        {
            Id = "opp-narrow",
            Deadline = Today.AddDays(90),
            LastVerified = Today,
            Rules = new ObjectRules
            {
                Location = "Jämtland",
                Industries = new List<string> { "agriculture" }
            }
        };

        var match = MatchEvaluator.Evaluate(profile, opp, Today);

        Assert.Equal(EligibilityResult.Fail, match.Eligibility);
        Assert.True(match.Score <= 25, $"expected capped score, got {match.Score}");
    }

    [Fact]
    public void Missing_employee_count_never_scores_the_size_factor()
    {
        var profile = Hotel();
        profile.Employees = null;

        var match = MatchEvaluator.Evaluate(profile, EnergyGrant(), Today);

        Assert.Equal(0, match.Breakdown.Size);
        Assert.Equal(EligibilityResult.Unknown, match.Eligibility);
    }
}
