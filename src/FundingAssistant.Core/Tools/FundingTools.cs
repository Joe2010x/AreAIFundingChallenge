using FundingAssistant.Core.Data;
using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Integrations;
using FundingAssistant.Core.Matching;
using FundingAssistant.Core.Services;

namespace FundingAssistant.Core.Tools;

/// <summary>
/// The shared tool surface. Both the REST API and the MCP server call these methods, so
/// the "scanner" is one implementation with two delivery surfaces (see ADR-003).
/// </summary>
public partial class FundingTools
{
    private readonly FundingStore _store;
    private readonly ScbClient? _scb;
    private readonly FundingAssistantService? _assistant;

    public FundingTools(FundingStore store, ScbClient? scb = null, FundingAssistantService? assistant = null)
    {
        _store = store;
        _scb = scb;
        _assistant = assistant;
    }

    public FundingStore Store => _store;

    /// <summary>Tool: dashboard overview numbers.</summary>
    public Overview GetOverview() => DashboardService.Build(_store);

    /// <summary>
    /// Tool: what is live, what is a fallback, and what is simply unavailable.
    /// Surfaced so the UI can say "AI_API_KEY is missing" instead of pretending.
    /// </summary>
    public List<SourceStatus> GetSourceStatus()
    {
        var ai = _assistant?.Ai ?? new AiClient(new HttpClient(), "", "", "");
        var scb = _scb ?? new ScbClient(new HttpClient(), "csv", "", "");

        return SourceStatusRegistry.Build(
            ai,
            scb,
            Environment.GetEnvironmentVariable("SCB_MODE"),
            Environment.GetEnvironmentVariable("SCB_FALLBACK_CSV"));
    }

    /// <summary>Tool: list SCB-registered businesses with a workplace in Åre (2321).</summary>
    public async Task<ScbResult> ListBusinessesAsync(CancellationToken ct = default)
    {
        if (_scb is null)
        {
            return new ScbResult { Workplaces = _store.Workplaces.ToList(), DataSource = "scb-csv" };
        }

        return await _scb.GetAreWorkplacesAsync(ct);
    }

    /// <summary>Tool: historical funding records for one organisation number.</summary>
    public List<FundingRecord> GetFundingHistory(string orgNumber) =>
        _store.RecordsFor(orgNumber).ToList();

    /// <summary>Tool: build the full funding roadmap for a profile.</summary>
    public Roadmap BuildRoadmap(Profile profile) =>
        RoadmapBuilder.Build(profile, _store, DateOnly.FromDateTime(DateTime.UtcNow));

    /// <summary>
    /// Tool: build a roadmap from an organisation number alone — the "no questionnaire"
    /// path from the challenge brief.
    /// </summary>
    public Roadmap BuildRoadmapForOrgNumber(string orgNumber)
    {
        var business = _store.FindBusiness(orgNumber);
        return BuildRoadmap(ProfileFromBusiness(orgNumber, business));
    }
}
