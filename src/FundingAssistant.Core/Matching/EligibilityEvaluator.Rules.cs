using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Matching;

public static partial class EligibilityEvaluator
{
    private static void EvaluateLocation(Profile profile, ObjectRules rules, List<RuleEvaluation> results)
    {
        if (string.IsNullOrWhiteSpace(rules.Location)) return;

        var required = rules.Location.Trim();
        var actual = (profile.Location ?? "").Trim();

        if (actual.Length == 0)
        {
            results.Add(new("Business must be located in " + required, EligibilityResult.Unknown,
                "The business location is not recorded."));
        }
        else if (EligibilitySynonyms.LocationMatches(actual, required))
        {
            results.Add(new("Business must be located in " + required, EligibilityResult.Pass,
                actual + " is within " + required + "."));
        }
        else
        {
            results.Add(new("Business must be located in " + required, EligibilityResult.Fail,
                actual + " is not within " + required + "."));
        }
    }

    private static void EvaluateIndustry(Profile profile, ObjectRules rules, List<RuleEvaluation> results)
    {
        if (rules.Industries is not { Count: > 0 }) return;

        var wanted = string.Join(", ", rules.Industries);

        if (string.IsNullOrWhiteSpace(profile.Industry))
        {
            results.Add(new("Business must operate in: " + wanted, EligibilityResult.Unknown,
                "The business industry is not recorded."));
        }
        else if (EligibilitySynonyms.IndustryMatches(profile.Industry, rules.Industries))
        {
            results.Add(new("Business must operate in: " + wanted, EligibilityResult.Pass,
                profile.Industry + " is a listed target industry."));
        }
        else
        {
            results.Add(new("Business must operate in: " + wanted, EligibilityResult.Fail,
                profile.Industry + " is not a listed target industry."));
        }
    }

    private static void EvaluateEmployees(Profile profile, ObjectRules rules, List<RuleEvaluation> results)
    {
        if (rules.MaxEmployees.HasValue) EvaluateEmployeeBound(profile, rules.MaxEmployees.Value, upper: true, results);
        if (rules.MinEmployees.HasValue) EvaluateEmployeeBound(profile, rules.MinEmployees.Value, upper: false, results);
    }

    private static void EvaluateEmployeeBound(Profile profile, int limit, bool upper, List<RuleEvaluation> results)
    {
        var requirement = upper
            ? $"Business must have at most {limit} employees"
            : $"Business must have at least {limit} employees";

        if (profile.Employees is null)
        {
            results.Add(new(requirement, EligibilityResult.Unknown, "Employee count is not recorded."));
            return;
        }

        var actual = profile.Employees.Value;
        var ok = upper ? actual <= limit : actual >= limit;

        results.Add(new(requirement,
            ok ? EligibilityResult.Pass : EligibilityResult.Fail,
            ok ? $"{actual} employees." : $"{actual} employees does not meet the limit of {limit}."));
    }

    private static void EvaluateTurnover(Profile profile, ObjectRules rules, List<RuleEvaluation> results)
    {
        if (rules.MaxTurnoverSek.HasValue) EvaluateTurnoverBound(profile, rules.MaxTurnoverSek.Value, upper: true, results);
        if (rules.MinTurnoverSek.HasValue) EvaluateTurnoverBound(profile, rules.MinTurnoverSek.Value, upper: false, results);
    }

    private static void EvaluateTurnoverBound(Profile profile, decimal limit, bool upper, List<RuleEvaluation> results)
    {
        var requirement = upper
            ? $"Turnover must be at most {limit:N0} SEK"
            : $"Turnover must be at least {limit:N0} SEK";

        if (profile.TurnoverSek is null)
        {
            results.Add(new(requirement, EligibilityResult.Unknown, "Turnover is not recorded."));
            return;
        }

        var actual = profile.TurnoverSek.Value;
        var ok = upper ? actual <= limit : actual >= limit;

        results.Add(new(requirement,
            ok ? EligibilityResult.Pass : EligibilityResult.Fail,
            ok ? $"{actual:N0} SEK." : $"{actual:N0} SEK does not meet the limit of {limit:N0} SEK."));
    }

    private static void EvaluatePurpose(Profile profile, ObjectRules rules, List<RuleEvaluation> results)
    {
        if (rules.PurposeKeywords is not { Count: > 0 }) return;

        var requirement = "Project purpose must relate to: " + string.Join(", ", rules.PurposeKeywords);
        var haystack = (profile.FundingPurpose + " " + profile.ProjectDescription).ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(haystack))
        {
            results.Add(new(requirement, EligibilityResult.Unknown, "No project description was provided."));
            return;
        }

        var hit = rules.PurposeKeywords
            .FirstOrDefault(k => haystack.Contains(k.ToLowerInvariant()));

        results.Add(hit is null
            ? new(requirement, EligibilityResult.Fail, "The stated purpose does not reference a listed theme.")
            : new(requirement, EligibilityResult.Pass, $"Matched keyword \"{hit}\"."));
    }
}
