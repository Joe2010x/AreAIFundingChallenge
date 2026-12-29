using FundingAssistant.Core.Integrations;
using Xunit;

namespace FundingAssistant.Tests;

/// <summary>
/// The "what is missing" report must always tell the truth about which sources are live
/// and which are substitutes — that is the point of the status endpoint.
/// </summary>
public class SourceStatusTests
{
    private static AiClient Ai(string key) => new(new HttpClient(), "https://x/v1", "model", key);
    private static ScbClient Scb(string mode) => new(new HttpClient(), mode, "", "");

    [Fact]
    public void With_no_ai_key_the_ai_source_is_reported_as_fallback_not_live()
    {
        var sources = SourceStatusRegistry.Build(Ai(""), Scb("csv"), "csv", "");

        var ai = sources.Single(s => s.Key == "ai");

        Assert.Equal(SourceState.Fallback, ai.State);
        Assert.Equal("AI_API_KEY", ai.RequiredEnvVar);
        Assert.False(ai.IsLive);
        Assert.Contains("not set", ai.Message, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(ai.Fallback);
    }

    [Fact]
    public void With_an_ai_key_the_ai_source_is_reported_as_live()
    {
        var sources = SourceStatusRegistry.Build(Ai("sk-test-key"), Scb("csv"), "csv", "");

        Assert.Equal(SourceState.Live, sources.Single(s => s.Key == "ai").State);
    }

    [Fact]
    public void Bolagsverket_is_reported_unavailable_not_silently_absent()
    {
        var sources = SourceStatusRegistry.Build(Ai(""), Scb("csv"), "csv", "");

        var b = sources.Single(s => s.Key == "bolagsverket");

        Assert.Equal(SourceState.Unavailable, b.State);
        Assert.Null(b.RequiredEnvVar); // no key would fix it — it needs authorised access
        Assert.Contains("authorised access", b.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Every_source_explains_itself_in_a_sentence()
    {
        var sources = SourceStatusRegistry.Build(Ai(""), Scb("csv"), "csv", "");

        Assert.NotEmpty(sources);
        Assert.All(sources, s =>
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Key));
            Assert.False(string.IsNullOrWhiteSpace(s.Name));
            Assert.False(string.IsNullOrWhiteSpace(s.Message));
        });
    }

    [Fact]
    public void The_report_names_the_environment_variable_for_every_configurable_source()
    {
        var sources = SourceStatusRegistry.Build(Ai(""), Scb("csv"), "csv", "");

        Assert.Contains(sources, s => s.Key == "ai" && s.RequiredEnvVar == "AI_API_KEY");
        Assert.Contains(sources, s => s.Key == "scb" && s.RequiredEnvVar == "SCB_API_BASE");
    }
}
