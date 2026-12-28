namespace FundingAssistant.Core.Domain;

/// <summary>Provenance for every row in the system.</summary>
public class Source
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>registry | web | csv | manual</summary>
    public string Kind { get; set; } = "manual";
    public string Url { get; set; } = "";
    public DateOnly RetrievedAt { get; set; }
    public string Note { get; set; } = "";
}

public class Business
{
    public string OrgNumber { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string LegalForm { get; set; } = "AB";
    public string SniCode { get; set; } = "";
    public string MunicipalityCode { get; set; } = "2321";
    public string RegisteredAddress { get; set; } = "";
    public int? Employees { get; set; }
    public decimal? TurnoverSek { get; set; }
    public string SourceId { get; set; } = "";
    public List<Workplace> Workplaces { get; set; } = new();
}

public class Workplace
{
    public string Id { get; set; } = "";
    public string BusinessOrgNumber { get; set; } = "";
    public string WorkplaceId { get; set; } = "";
    public string MunicipalityCode { get; set; } = "2321";
    public string Address { get; set; } = "";
    public string SniCode { get; set; } = "";
    public string SourceId { get; set; } = "";

    // Denormalised from the SCB export so the loader can build Business rows from the CSV.
    public string CompanyName { get; set; } = "";
    public string LegalForm { get; set; } = "AB";
    public int? Employees { get; set; }
}

public class FundingRecord
{
    public string Id { get; set; } = "";
    /// <summary>Null when the record cannot be tied to a registered business (e.g. sole proprietorship).</summary>
    public string? OrgNumber { get; set; }
    /// <summary>The company name exactly as published.</summary>
    public string CompanyNameRaw { get; set; } = "";
    public int Year { get; set; }
    /// <summary>Null when the amount is not established (e.g. unverified case titles).</summary>
    public decimal? AmountSek { get; set; }
    public string SupportType { get; set; } = "";
    public string DecisionReference { get; set; } = "";
    public Confidence Confidence { get; set; } = Confidence.Unknown;
    public string SourceId { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public DateOnly? LastVerified { get; set; }
    public string Note { get; set; } = "";
}

public class FundingOpportunity
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Provider { get; set; } = "";
    public FundingType FundingType { get; set; } = FundingType.Grant;
    public string Description { get; set; } = "";
    public List<string> TargetIndustries { get; set; } = new();
    public List<string> EligibleLocations { get; set; } = new();
    public List<string> EligibleBusinessSizes { get; set; } = new();
    public int? MinEmployees { get; set; }
    public int? MaxEmployees { get; set; }
    public decimal? MinTurnoverSek { get; set; }
    public decimal? MaxTurnoverSek { get; set; }
    /// <summary>Null = continuous / no deadline. A non-null date is always checked against today.</summary>
    public DateOnly? Deadline { get; set; }
    public decimal? AmountMinSek { get; set; }
    public decimal? AmountMaxSek { get; set; }
    public string OfficialUrl { get; set; } = "";
    public string SourceId { get; set; } = "";
    public DateOnly? LastVerified { get; set; }
    /// <summary>Machine-checkable rules. See <see cref="Matching.Rule"/>. JSON in the store, typed here.</summary>
    public ObjectRules Rules { get; set; } = new();
}

/// <summary>Serialisable rule set for an opportunity.</summary>
public class ObjectRules
{
    /// <summary>e.g. "Jämtland" — the business location must be inside this region.</summary>
    public string? Location { get; set; }
    public int? MaxEmployees { get; set; }
    public int? MinEmployees { get; set; }
    public decimal? MaxTurnoverSek { get; set; }
    public decimal? MinTurnoverSek { get; set; }
    /// <summary>Industry tokens; a business matches if its industry is one of these (synonyms resolved).</summary>
    public List<string>? Industries { get; set; }
    /// <summary>Free-text keywords that indicate a purpose match (e.g. "energy efficiency").</summary>
    public List<string>? PurposeKeywords { get; set; }
    /// <summary>Set when the rule is a fixed statutory rule (e.g. employer-contribution relief).</summary>
    public string? StatutoryNote { get; set; }
}

/// <summary>A business profile — derived from the SCB register, optionally enriched by the owner.</summary>
public class Profile
{
    public string Id { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string? OrgNumber { get; set; }
    public string Location { get; set; } = "";
    public string MunicipalityCode { get; set; } = "2321";
    public string Industry { get; set; } = "";
    public int? Employees { get; set; }
    public decimal? TurnoverSek { get; set; }
    public string FundingPurpose { get; set; } = "";
    public string ProjectDescription { get; set; } = "";
    public string RawText { get; set; } = "";
}

public class Match
{
    public string ProfileId { get; set; } = "";
    public string OpportunityId { get; set; } = "";
    public int Score { get; set; }
    public OpportunityStatus Status { get; set; }
    public EligibilityResult Eligibility { get; set; }
    public List<RuleEvaluation> Rules { get; set; } = new();
    public MatchBreakdown Breakdown { get; set; } = new();
    public DateTime EvaluatedAtUtc { get; set; }
}

public class RuleEvaluation
{
    public string Requirement { get; set; } = "";
    public EligibilityResult Result { get; set; }
    public string Detail { get; set; } = "";

    public RuleEvaluation() { }

    public RuleEvaluation(string requirement, EligibilityResult result, string detail)
    {
        Requirement = requirement;
        Result = result;
        Detail = detail;
    }
}

public class MatchBreakdown
{
    public int Industry { get; set; }
    public int Location { get; set; }
    public int Size { get; set; }
    public int Purpose { get; set; }
    public int Urgency { get; set; }
}
