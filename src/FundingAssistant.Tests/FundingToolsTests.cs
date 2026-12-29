using FundingAssistant.Core.Data;
using FundingAssistant.Core.Tools;
using Xunit;

namespace FundingAssistant.Tests;

public class FundingToolsTests
{
    private readonly FundingTools _tools = new(FundingStore.FromSeed());

    [Fact]
    public void A_roadmap_can_be_built_from_an_org_number_alone()
    {
        // This is the "no questionnaire" path from the challenge brief.
        var roadmap = _tools.BuildRoadmapForOrgNumber("556000-0001");

        Assert.Equal("Åre Alpin Lodge AB", roadmap.Profile.CompanyName);
        Assert.NotEmpty(roadmap.AvailableNow);
    }

    [Fact]
    public void Unknown_org_number_still_produces_a_profile_without_throwing()
    {
        var roadmap = _tools.BuildRoadmapForOrgNumber("999999-9999");

        Assert.Equal("999999-9999", roadmap.Profile.OrgNumber);
        Assert.Equal("Åre", roadmap.Profile.Location);
    }

    [Fact]
    public void History_is_attached_for_a_known_recipient()
    {
        var history = _tools.GetFundingHistory("556973-5953");

        Assert.Single(history);
        Assert.Equal(3_480_000m, history[0].AmountSek);
    }

    [Fact]
    public void Search_finds_records_by_company_name()
    {
        var results = _tools.SearchFundingHistory("Lundstams");

        Assert.Single(results);
        Assert.Equal("Lundstams Återvinning AB", results[0].CompanyNameRaw);
    }

    [Fact]
    public void Search_by_year_returns_only_that_year()
    {
        var results = _tools.SearchFundingHistory(null, 2026);

        Assert.All(results, r => Assert.Equal(2026, r.Year));
        Assert.Contains(results, r => r.Confidence == Core.Domain.Confidence.Unverified);
    }

    [Fact]
    public void Closed_opportunities_are_filtered_by_status()
    {
        var closed = _tools.ListOpportunities(status: Core.Domain.OpportunityStatus.Closed);

        Assert.Single(closed);
        Assert.Equal("opp-closed-tourism-campaign", closed[0].Id);
    }

    [Fact]
    public void Tax_relief_is_filterable_as_its_own_funding_type()
    {
        var taxRelief = _tools.ListOpportunities(fundingType: Core.Domain.FundingType.TaxRelief);

        Assert.Single(taxRelief);
    }

    [Fact]
    public void Sni_codes_map_to_the_industry_vocabulary()
    {
        Assert.Equal("hospitality", FundingTools.IndustryFromSni("55100"));
        Assert.Equal("tourism", FundingTools.IndustryFromSni("79000"));
        Assert.Equal("agriculture", FundingTools.IndustryFromSni("01000"));
        Assert.Equal("small_business", FundingTools.IndustryFromSni("62010"));
    }

    [Fact]
    public async Task Explain_works_without_an_ai_key()
    {
        var roadmap = _tools.BuildRoadmapForOrgNumber("556000-0001");
        var first = roadmap.AvailableNow[0];

        var explanation = await _tools.ExplainAsync(roadmap.Profile, first.Opportunity.Id);

        Assert.Equal("template", explanation.Source);
        Assert.Contains("not an official funding decision", explanation.Text);
        Assert.Contains(first.Opportunity.OfficialUrl, explanation.Text);
    }

    [Fact]
    public async Task Draft_marks_missing_information_with_placeholders()
    {
        var roadmap = _tools.BuildRoadmapForOrgNumber("556000-0001");
        var first = roadmap.AvailableNow[0];

        var draft = await _tools.DraftApplicationAsync(roadmap.Profile, first.Opportunity.Id);

        Assert.Contains("[CONFIRM:", draft.Text);
        Assert.Contains(first.Opportunity.OfficialUrl, draft.Text);
    }
}
