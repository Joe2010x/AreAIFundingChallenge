using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Matching;

/// <summary>
/// Evaluates an opportunity's rules against a business profile.
///
/// The rule that matters: a missing value produces <see cref="EligibilityResult.Unknown"/>,
/// never <see cref="EligibilityResult.Pass"/>. The API cannot represent "eligible" for a
/// profile we know nothing about, which is what the challenge's ground rule demands.
/// </summary>
public static partial class EligibilityEvaluator
{
    public static IReadOnlyList<RuleEvaluation> Evaluate(Profile profile, FundingOpportunity opportunity)
    {
        var rules = opportunity.Rules;
        var results = new List<RuleEvaluation>();

        EvaluateLocation(profile, rules, results);
        EvaluateIndustry(profile, rules, results);
        EvaluateEmployees(profile, rules, results);
        EvaluateTurnover(profile, rules, results);
        EvaluatePurpose(profile, rules, results);

        return results;
    }

    /// <summary>Overall result: Fail wins, then Unknown, then Pass.</summary>
    public static EligibilityResult Overall(IReadOnlyList<RuleEvaluation> rules)
    {
        if (rules.Count == 0) return EligibilityResult.Unknown;
        if (rules.Any(r => r.Result == EligibilityResult.Fail)) return EligibilityResult.Fail;
        if (rules.Any(r => r.Result == EligibilityResult.Unknown)) return EligibilityResult.Unknown;
        return EligibilityResult.Pass;
    }
}
