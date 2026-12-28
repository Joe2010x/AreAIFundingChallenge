using FundingAssistant.Core.Data;
using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Matching;
using FundingAssistant.Core.Services;
using Xunit;

namespace FundingAssistant.Tests;

public class RoadmapTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);

    private readonly FundingStore _store = FundingStore.FromSeed();

    [Fact]
    public void The_closed_example_never_appears_in_available_now()
    {
        var profile = new Profile
        {
            Id = "p1",
            CompanyName = "Åre Alpin Lodge AB",
            Location = "Åre",
            Industry = "hospitality",
            Employees = 8,
            FundingPurpose = "tourism campaign",
            ProjectDescription = "tourism marketing campaign"
        };

        var roadmap = RoadmapBuilder.Build(profile, _store, Today);

        Assert.DoesNotContain(roadmap.AvailableNow, i => i.Opportunity.Id == "opp-closed-tourism-campaign");
        Assert.DoesNotContain(roadmap.Deadlines, d => d.OpportunityId == "opp-closed-tourism-campaign");
    }

    [Fact]
    public void Every_available_item_carries_an_official_source_and_a_match_score()
    {
        var profile = new Profile
        {
            Id = "p2",
            Location = "Åre",
            Industry = "hospitality",
            Employees = 8,
            FundingPurpose = "energy efficiency",
            ProjectDescription = "energy-efficient heating"
        };

        var roadmap = RoadmapBuilder.Build(profile, _store, Today);

        Assert.NotEmpty(roadmap.AvailableNow);
        Assert.All(roadmap.AvailableNow, i =>
        {
            Assert.False(string.IsNullOrWhiteSpace(i.Opportunity.OfficialUrl));
            Assert.NotNull(i.Opportunity.LastVerified);
            Assert.InRange(i.Match.Score, 0, 100);
            Assert.NotEqual(EligibilityResult.Fail, i.Match.Eligibility);
        });
    }

    [Fact]
    public void Past_grants_are_attached_for_a_known_org_number()
    {
        var profile = new Profile { Id = "p3", OrgNumber = "556973-5953", Location = "Åre" };

        var roadmap = RoadmapBuilder.Build(profile, _store, Today);

        Assert.Single(roadmap.PastGrants);
        Assert.Equal(3_480_000m, roadmap.PastGrants[0].AmountSek);
    }

    [Fact]
    public void Roadmap_always_carries_the_disclaimer()
    {
        var roadmap = RoadmapBuilder.Build(new Profile { Id = "p4" }, _store, Today);
        Assert.Contains("not an official funding decision", roadmap.Disclaimer);
    }

    [Fact]
    public void Dashboard_numbers_come_from_the_seed_data()
    {
        var overview = DashboardService.Build(_store);

        Assert.Equal("2321", overview.MunicipalityCode);
        Assert.Equal(12_847_327m, overview.ConfirmedSupport2025Sek);
        Assert.Equal(15, overview.ConfirmedSupport2025AwardDecisions);
        Assert.Equal(16, overview.UnverifiedCases);
        Assert.NotEmpty(overview.SupportBreakdown);

        // The breakdown is a slice of the published total, so it can never exceed it.
        var breakdownTotal = overview.SupportBreakdown.Sum(s => s.TotalSek);
        Assert.True(breakdownTotal > 0, "expected confirmed 2025 awards in the breakdown");
        Assert.True(breakdownTotal <= overview.ConfirmedSupport2025Sek,
            $"breakdown {breakdownTotal} exceeds the published aggregate {overview.ConfirmedSupport2025Sek}");
    }
}
