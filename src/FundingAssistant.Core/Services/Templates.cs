using System.Text;
using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Services;

/// <summary>Prompt builders and deterministic fallbacks for the assistant.</summary>
internal static class Templates
{
    internal static string ExplainPrompt(Profile profile, FundingOpportunity opportunity, Match match)
    {
        var ruleText = string.Join("\n", match.Rules.Select(r =>
            $"- {r.Requirement} => {r.Result} ({r.Detail})"));

        return
            $"BUSINESS\nName: {profile.CompanyName}\nLocation: {profile.Location}\nIndustry: {profile.Industry}\n" +
            $"Employees: {profile.Employees?.ToString() ?? "UNKNOWN"}\n" +
            $"Turnover: {profile.TurnoverSek?.ToString("N0") ?? "UNKNOWN"} SEK\n" +
            $"Purpose: {profile.FundingPurpose}\nDescription: {profile.ProjectDescription}\n\n" +
            $"OPPORTUNITY\nName: {opportunity.Name}\nProvider: {opportunity.Provider}\nType: {opportunity.FundingType}\n" +
            $"Description: {opportunity.Description}\n" +
            $"Deadline: {opportunity.Deadline?.ToString("yyyy-MM-dd") ?? "none / continuous"}\n" +
            $"Official source: {opportunity.OfficialUrl}\n\n" +
            $"RULE RESULTS (computed, not to be changed)\n{ruleText}\n\n" +
            $"Relevance score: {match.Score}/100 (relevance, not a probability of funding)\n" +
            $"Overall eligibility: {match.Eligibility}\n\n" +
            "Write: why it may match, which conditions are met, which must be confirmed, and what to prepare. " +
            "Do not change the rule results.";
    }

    internal static string DraftPrompt(Profile profile, FundingOpportunity opportunity, Match match)
    {
        return
            "Write an application draft with these sections: Business description, Project proposal, " +
            "Budget outline, Expected impact.\n\n" +
            $"BUSINESS\nName: {profile.CompanyName}\nLocation: {profile.Location}\nIndustry: {profile.Industry}\n" +
            $"Employees: {profile.Employees?.ToString() ?? "UNKNOWN"}\nPurpose: {profile.FundingPurpose}\n" +
            $"Description: {profile.ProjectDescription}\n\n" +
            $"OPPORTUNITY\n{opportunity.Name} — {opportunity.Provider}\n{opportunity.Description}\n" +
            $"Official source: {opportunity.OfficialUrl}\n\n" +
            "Where information is missing, insert a clearly marked placeholder [CONFIRM: ...] instead of inventing it.";
    }

    internal static string Explanation(Profile profile, FundingOpportunity opportunity, Match match)
    {
        var met = match.Rules.Where(r => r.Result == EligibilityResult.Pass)
            .Select(r => "• " + r.Requirement).ToList();

        var unknown = match.Rules.Where(r => r.Result == EligibilityResult.Unknown)
            .Select(r => "• " + r.Requirement + " — " + r.Detail).ToList();

        var sb = new StringBuilder();
        sb.AppendLine($"{opportunity.Name} ({opportunity.Provider}) — relevance {match.Score}/100.");
        sb.AppendLine($"Status: {match.Status}. Overall eligibility: {match.Eligibility}.");
        sb.AppendLine();

        if (met.Count > 0)
        {
            sb.AppendLine("Conditions that appear to be met:");
            sb.AppendLine(string.Join("\n", met));
            sb.AppendLine();
        }

        if (unknown.Count > 0)
        {
            sb.AppendLine("Conditions that must be confirmed:");
            sb.AppendLine(string.Join("\n", unknown));
            sb.AppendLine();
        }

        sb.AppendLine($"Always verify with the official source: {opportunity.OfficialUrl}");
        sb.AppendLine("Guidance only — not an official funding decision.");
        return sb.ToString();
    }

    internal static string Draft(Profile profile, FundingOpportunity opportunity)
    {
        return
            $"# Application draft — {opportunity.Name}\n\n" +
            $"## Business description\n{profile.CompanyName}, {profile.Location}. " +
            "[CONFIRM: legal form, registration number, number of employees, turnover]\n\n" +
            $"## Project proposal\n{profile.FundingPurpose}\n{profile.ProjectDescription}\n" +
            "[CONFIRM: timeline, milestones, scope]\n\n" +
            "## Budget outline\n[CONFIRM: costs, own contribution, requested amount]\n\n" +
            "## Expected impact\n[CONFIRM: jobs, customers, sustainability effect]\n\n" +
            $"Official source: {opportunity.OfficialUrl}\n" +
            "Guidance only — not an official funding decision.";
    }
}
