using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Matching;
using Xunit;

namespace FundingAssistant.Tests;

public class EligibilityEvaluatorTests
{
    private static FundingOpportunity Opportunity(ObjectRules rules) => new()
    {
        Id = "test",
        Name = "Test opportunity",
        Rules = rules
    };

    [Fact]
    public void Location_in_Are_passes_a_Jamtland_requirement()
    {
        var profile = new Profile { Location = "Åre" };
        var opp = Opportunity(new ObjectRules { Location = "Jämtland" });

        var rules = EligibilityEvaluator.Evaluate(profile, opp);

        Assert.Equal(EligibilityResult.Pass, rules.Single().Result);
    }

    [Fact]
    public void Missing_employees_is_unknown_never_pass()
    {
        var profile = new Profile { Location = "Åre", Employees = null };
        var opp = Opportunity(new ObjectRules { MaxEmployees = 10 });

        var result = EligibilityResultOf(profile, opp);

        Assert.Equal(EligibilityResult.Unknown, result);
    }

    [Fact]
    public void Unknown_employee_count_does_not_render_as_eligible()
    {
        // The rule that protects the challenge's ground rules.
        var profile = new Profile { Location = "Åre", Industry = "tourism", Employees = null };
        var opp = Opportunity(new ObjectRules { Location = "Jämtland", MaxEmployees = 10 });

        var overall = EligibilityEvaluator.Overall(EligibilityEvaluator.Evaluate(profile, opp));

        Assert.NotEqual(EligibilityResult.Pass, overall);
        Assert.Equal(EligibilityResult.Unknown, overall);
    }

    [Fact]
    public void Too_many_employees_fails()
    {
        var profile = new Profile { Employees = 40 };
        var opp = Opportunity(new ObjectRules { MaxEmployees = 10 });

        Assert.Equal(EligibilityResult.Fail, EligibilityResultOf(profile, opp));
    }

    [Fact]
    public void Missing_turnover_is_unknown()
    {
        var profile = new Profile { TurnoverSek = null };
        var opp = Opportunity(new ObjectRules { MaxTurnoverSek = 50_000_000 });

        Assert.Equal(EligibilityResult.Unknown, EligibilityResultOf(profile, opp));
    }

    [Fact]
    public void Hospitality_matches_a_tourism_programme()
    {
        var profile = new Profile { Industry = "hospitality" };
        var opp = Opportunity(new ObjectRules { Industries = new List<string> { "tourism" } });

        Assert.Equal(EligibilityResult.Pass, EligibilityResultOf(profile, opp));
    }

    [Fact]
    public void Missing_industry_is_unknown()
    {
        var profile = new Profile { Industry = "" };
        var opp = Opportunity(new ObjectRules { Industries = new List<string> { "tourism" } });

        Assert.Equal(EligibilityResult.Unknown, EligibilityResultOf(profile, opp));
    }

    [Fact]
    public void Fail_beats_unknown_in_the_overall_result()
    {
        var profile = new Profile { Location = "Stockholm", Employees = null };
        var opp = Opportunity(new ObjectRules { Location = "Jämtland", MaxEmployees = 10 });

        var overall = EligibilityEvaluator.Overall(EligibilityEvaluator.Evaluate(profile, opp));

        Assert.Equal(EligibilityResult.Fail, overall);
    }

    [Fact]
    public void No_rules_at_all_is_unknown()
    {
        var overall = EligibilityEvaluator.Overall(
            EligibilityEvaluator.Evaluate(new Profile(), Opportunity(new ObjectRules())));

        Assert.Equal(EligibilityResult.Unknown, overall);
    }

    private static EligibilityResult EligibilityResultOf(Profile profile, FundingOpportunity opportunity) =>
        EligibilityEvaluator.Evaluate(profile, opportunity).Single().Result;
}
