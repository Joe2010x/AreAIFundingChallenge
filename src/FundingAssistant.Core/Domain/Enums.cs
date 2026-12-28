namespace FundingAssistant.Core.Domain;

/// <summary>How trustworthy a funding record is. Mirrors the confidence vocabulary in docs/data-sources.md.</summary>
public enum Confidence
{
    /// <summary>An official decision document exists and is linked.</summary>
    Confirmed,
    /// <summary>Reported by media or a committee agenda; decision not retrieved.</summary>
    Reported,
    /// <summary>Case title only — outcome unknown.</summary>
    Unverified,
    /// <summary>Data missing.</summary>
    Unknown
}

/// <summary>Result of evaluating one requirement against a business profile.</summary>
public enum EligibilityResult
{
    Pass,
    Fail,
    /// <summary>Data is missing to decide. Never rendered as "eligible".</summary>
    Unknown
}

/// <summary>Whether a funding opportunity is currently open. Computed, never trusted from input.</summary>
public enum OpportunityStatus
{
    Open,
    ClosingSoon,
    Closed,
    NeedsVerification
}

/// <summary>Kind of funding.</summary>
public enum FundingType
{
    Grant,
    Loan,
    TaxRelief
}
