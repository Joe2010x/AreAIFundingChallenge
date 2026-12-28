using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Matching;
using Xunit;

namespace FundingAssistant.Tests;

public class OpportunityStatusTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);

    [Fact]
    public void Passed_deadline_is_closed_even_if_the_record_claims_open()
    {
        var opp = new FundingOpportunity
        {
            Deadline = Today.AddDays(-1),
            LastVerified = Today
        };

        Assert.Equal(OpportunityStatus.Closed, OpportunityStatusCalculator.Compute(opp, Today));
    }

    [Fact]
    public void Deadline_inside_the_window_is_closing_soon()
    {
        var opp = new FundingOpportunity
        {
            Deadline = Today.AddDays(10),
            LastVerified = Today
        };

        Assert.Equal(OpportunityStatus.ClosingSoon, OpportunityStatusCalculator.Compute(opp, Today));
    }

    [Fact]
    public void Far_deadline_is_open()
    {
        var opp = new FundingOpportunity
        {
            Deadline = Today.AddDays(120),
            LastVerified = Today
        };

        Assert.Equal(OpportunityStatus.Open, OpportunityStatusCalculator.Compute(opp, Today));
    }

    [Fact]
    public void Continuous_opportunity_is_open_when_verified_recently()
    {
        var opp = new FundingOpportunity { Deadline = null, LastVerified = Today };

        Assert.Equal(OpportunityStatus.Open, OpportunityStatusCalculator.Compute(opp, Today));
    }

    [Fact]
    public void Stale_verification_needs_verification_not_open()
    {
        var opp = new FundingOpportunity
        {
            Deadline = Today.AddDays(120),
            LastVerified = Today.AddDays(-400)
        };

        Assert.Equal(OpportunityStatus.NeedsVerification, OpportunityStatusCalculator.Compute(opp, Today));
    }

    [Fact]
    public void Missing_verification_date_needs_verification()
    {
        var opp = new FundingOpportunity { Deadline = Today.AddDays(120), LastVerified = null };

        Assert.Equal(OpportunityStatus.NeedsVerification, OpportunityStatusCalculator.Compute(opp, Today));
    }
}
