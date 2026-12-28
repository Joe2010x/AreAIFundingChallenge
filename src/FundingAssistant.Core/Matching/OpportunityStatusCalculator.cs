using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Matching;

/// <summary>
/// Status is computed from the data — never taken on trust from a text field.
///
/// The challenge's third ground rule: "Never present a closed call as open."
/// So a passed deadline always yields <see cref="OpportunityStatus.Closed"/>, and an
/// opportunity whose source has not been verified for a long time yields
/// <see cref="OpportunityStatus.NeedsVerification"/> rather than being called open.
/// </summary>
public static class OpportunityStatusCalculator
{
    /// <summary>How long a verification is considered fresh.</summary>
    public static readonly TimeSpan VerificationWindow = TimeSpan.FromDays(180);

    /// <summary>An open opportunity becomes "closing soon" within this many days.</summary>
    public const int ClosingSoonDays = 30;

    public static OpportunityStatus Compute(FundingOpportunity opportunity, DateOnly today)
    {
        // A passed deadline is decisive — regardless of what anyone wrote.
        if (opportunity.Deadline.HasValue && opportunity.Deadline.Value < today)
        {
            return OpportunityStatus.Closed;
        }

        // No verification date at all means we cannot vouch for the status.
        if (opportunity.LastVerified is null)
        {
            return OpportunityStatus.NeedsVerification;
        }

        var age = today.ToDateTime(TimeOnly.MinValue) - opportunity.LastVerified.Value.ToDateTime(TimeOnly.MinValue);
        if (age > VerificationWindow)
        {
            return OpportunityStatus.NeedsVerification;
        }

        if (opportunity.Deadline.HasValue)
        {
            var daysLeft = opportunity.Deadline.Value.DayNumber - today.DayNumber;
            if (daysLeft <= ClosingSoonDays) return OpportunityStatus.ClosingSoon;
        }

        return OpportunityStatus.Open;
    }
}
