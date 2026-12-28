using FundingAssistant.Core.Data;
using FundingAssistant.Core.Domain;
using Xunit;

namespace FundingAssistant.Tests;

/// <summary>
/// Guards the numbers we publish. If someone edits the seed data, these fail loudly
/// instead of the dashboard quietly showing something wrong.
/// </summary>
public class SeedInvariantTests
{
    private readonly SeedData _seed = SeedLoader.Load();

    [Fact]
    public void Official_2025_aggregate_is_exactly_as_reported()
    {
        Assert.Equal(12_847_327m, FundingStore.ConfirmedSupport2025Sek);
        Assert.Equal(15, FundingStore.ConfirmedSupport2025AwardDecisions);
    }

    [Fact]
    public void There_are_ten_confirmed_2025_individual_decisions()
    {
        var confirmed2025 = _seed.FundingRecords
            .Where(r => r.Year == 2025 && r.Confidence == Confidence.Confirmed)
            .ToList();

        // 10 published individual decisions + 1 special operating support (also confirmed)
        Assert.Equal(11, confirmed2025.Count);
        Assert.Equal(10, confirmed2025.Count(r => r.SupportType != "Special operating support — commercial services"));
    }

    [Fact]
    public void Every_confirmed_record_has_a_decision_link_and_a_verification_date()
    {
        foreach (var r in _seed.FundingRecords.Where(r => r.Confidence == Confidence.Confirmed))
        {
            Assert.False(string.IsNullOrWhiteSpace(r.SourceUrl), $"{r.Id} has no source URL");
            Assert.NotNull(r.LastVerified);
        }
    }

    [Fact]
    public void Unverified_2026_cases_carry_no_amount_and_are_never_confirmed()
    {
        var unverified = _seed.FundingRecords.Where(r => r.Confidence == Confidence.Unverified).ToList();

        Assert.Equal(16, unverified.Count);
        Assert.All(unverified, r => Assert.Null(r.AmountSek));
        Assert.All(unverified, r => Assert.Equal(2026, r.Year));
    }

    [Fact]
    public void Reported_award_is_not_marked_confirmed()
    {
        var storlien = _seed.FundingRecords.Single(r => r.Id == "rec-2026-reported-storlien");
        Assert.Equal(Confidence.Reported, storlien.Confidence);
        Assert.Equal(3_000_000m, storlien.AmountSek);
    }

    [Fact]
    public void Every_opportunity_has_an_official_url_and_a_verification_date()
    {
        Assert.NotEmpty(_seed.Opportunities);
        Assert.All(_seed.Opportunities, o =>
        {
            Assert.False(string.IsNullOrWhiteSpace(o.OfficialUrl), $"{o.Id} has no official URL");
            Assert.NotNull(o.LastVerified);
        });
    }

    [Fact]
    public void Every_record_references_a_known_source()
    {
        var sourceIds = _seed.Sources.Select(s => s.Id).ToHashSet();
        Assert.All(_seed.FundingRecords, r => Assert.Contains(r.SourceId, sourceIds));
        Assert.All(_seed.Opportunities, o => Assert.Contains(o.SourceId, sourceIds));
    }

    [Fact]
    public void Tax_relief_rule_from_the_challenge_card_is_modelled()
    {
        var relief = _seed.Opportunities.Single(o => o.Id == "opp-skatteverket-employer-relief");

        Assert.Equal(FundingType.TaxRelief, relief.FundingType);
        Assert.Contains("10 %", relief.Description);
        Assert.Contains("7,100", relief.Description);
        Assert.Equal("Åre", relief.Rules.Location);
    }
}
