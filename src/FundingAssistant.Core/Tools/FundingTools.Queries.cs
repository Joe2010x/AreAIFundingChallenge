using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Matching;
using FundingAssistant.Core.Services;

namespace FundingAssistant.Core.Tools;

public partial class FundingTools
{
    /// <summary>Tool: search funding decisions by company name, org number or support type.</summary>
    public List<FundingRecord> SearchFundingHistory(string? query, int? year = null)
    {
        var q = _store.FundingRecords.AsEnumerable();

        if (year.HasValue) q = q.Where(r => r.Year == year.Value);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var needle = query.Trim();
            q = q.Where(r =>
                r.CompanyNameRaw.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                r.SupportType.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
                (r.OrgNumber ?? "").Contains(needle, StringComparison.OrdinalIgnoreCase));
        }

        return q.OrderByDescending(r => r.AmountSek ?? 0).ToList();
    }

    /// <summary>Tool: list funding opportunities, optionally filtered.</summary>
    public List<FundingOpportunity> ListOpportunities(
        FundingType? fundingType = null,
        OpportunityStatus? status = null,
        string? industry = null)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var items = _store.Opportunities.AsEnumerable();

        if (fundingType.HasValue) items = items.Where(o => o.FundingType == fundingType.Value);

        if (status.HasValue)
        {
            items = items.Where(o => OpportunityStatusCalculator.Compute(o, today) == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(industry))
        {
            items = items.Where(o =>
                o.TargetIndustries.Any(i => i.Contains(industry, StringComparison.OrdinalIgnoreCase)));
        }

        return items.ToList();
    }

    /// <summary>Tool: evaluate one opportunity for a profile.</summary>
    public Match Evaluate(Profile profile, string opportunityId)
    {
        var opportunity = _store.FindOpportunity(opportunityId)
                          ?? throw new ArgumentException($"Unknown opportunity: {opportunityId}");

        return MatchEvaluator.Evaluate(profile, opportunity, DateOnly.FromDateTime(DateTime.UtcNow));
    }

    /// <summary>Maps an SCB business row into a profile without asking the owner anything.</summary>
    public Profile ProfileFromBusiness(string orgNumber, Business? business = null)
    {
        business ??= _store.FindBusiness(orgNumber);

        if (business is null)
        {
            return new Profile { Id = orgNumber, OrgNumber = orgNumber, Location = "Åre" };
        }

        return new Profile
        {
            Id = business.OrgNumber,
            OrgNumber = business.OrgNumber,
            CompanyName = business.CompanyName,
            Location = "Åre",
            MunicipalityCode = business.MunicipalityCode,
            Industry = IndustryFromSni(business.SniCode),
            Employees = business.Employees
        };
    }

    /// <summary>Maps an SCB SNI code to the industry vocabulary the rules use.</summary>
    public static string IndustryFromSni(string? sni)
    {
        if (string.IsNullOrWhiteSpace(sni)) return "";

        if (sni.StartsWith("55")) return "hospitality";
        if (sni.StartsWith("79")) return "tourism";
        if (sni.StartsWith("01") || sni.StartsWith("02")) return "agriculture";
        return "small_business";
    }

    /// <summary>Tool: explain a match in prose (AI when configured, template otherwise).</summary>
    public async Task<ExplainResponse> ExplainAsync(Profile profile, string opportunityId, CancellationToken ct = default)
    {
        var opportunity = _store.FindOpportunity(opportunityId)
                          ?? throw new ArgumentException($"Unknown opportunity: {opportunityId}");

        var match = MatchEvaluator.Evaluate(profile, opportunity, DateOnly.FromDateTime(DateTime.UtcNow));

        if (_assistant is null)
        {
            return new ExplainResponse { Text = Templates.Explanation(profile, opportunity, match) };
        }

        return await _assistant.ExplainAsync(profile, opportunity, match, ct);
    }

    /// <summary>Tool: draft an application (AI when configured, template otherwise).</summary>
    public async Task<DraftResponse> DraftApplicationAsync(Profile profile, string opportunityId, CancellationToken ct = default)
    {
        var opportunity = _store.FindOpportunity(opportunityId)
                          ?? throw new ArgumentException($"Unknown opportunity: {opportunityId}");

        var match = MatchEvaluator.Evaluate(profile, opportunity, DateOnly.FromDateTime(DateTime.UtcNow));

        if (_assistant is null)
        {
            return new DraftResponse { Text = Templates.Draft(profile, opportunity) };
        }

        return await _assistant.DraftApplicationAsync(profile, opportunity, match, ct);
    }
}
