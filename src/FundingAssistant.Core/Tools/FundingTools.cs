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
    private readonly KoladaClient? _kolada;
    private readonly FundingAssistantService? _assistant;
    private string? _scbMode;
    private string? _scbCsvPath;

    public FundingTools(
        FundingStore store,
        ScbClient? scb = null,
        FundingAssistantService? assistant = null,
        KoladaClient? kolada = null)
    {
        _store = store;
        _scb = scb;
        _kolada = kolada;
        _assistant = assistant;
    }

    public FundingStore Store => _store;

    /// <summary>
    /// Configuration used by the source status report. Set by the composition root so the
    /// report reflects the same config the clients were built from (not just the process
    /// environment, which .env values may not populate).
    /// </summary>
    public void ConfigureSourceStatus(string? scbMode, string? scbCsvPath)
    {
        _scbMode = scbMode;
        _scbCsvPath = scbCsvPath;
    }

    /// <summary>Tool: dashboard overview numbers.</summary>
    public Overview GetOverview() => DashboardService.Build(_store);

    /// <summary>
    /// Tool: what is live, what is a fallback, and what is simply unavailable — from
    /// configuration only (no network probe). The UI and MCP use <see cref="GetSourceStatusAsync"/>
    /// which probes the live APIs and reports the real state.
    /// </summary>
    public List<SourceStatus> GetSourceStatus()
    {
        var ai = _assistant?.Ai ?? new AiClient(new HttpClient(), "", "", "");
        var scb = _scb ?? new ScbClient(new HttpClient(), "csv", "", "");

        return SourceStatusRegistry.Build(
            ai,
            scb,
            _scbMode ?? Environment.GetEnvironmentVariable("SCB_MODE"),
            _scbCsvPath ?? Environment.GetEnvironmentVariable("SCB_FALLBACK_CSV"));
    }

    /// <summary>
    /// Tool: what is live, what is a fallback, and what is unavailable — after actually
    /// probing SCB and Kolada. Live only when the API answers; never seed data as live.
    /// </summary>
    public async Task<List<SourceStatus>> GetSourceStatusAsync(CancellationToken ct = default)
    {
        var ai = _assistant?.Ai ?? new AiClient(new HttpClient(), "", "", "");
        var scb = _scb ?? new ScbClient(new HttpClient(), "csv", "", "");

        return await SourceStatusRegistry.BuildAsync(
            ai,
            scb,
            _kolada,
            _scbMode ?? Environment.GetEnvironmentVariable("SCB_MODE"),
            _scbCsvPath ?? Environment.GetEnvironmentVariable("SCB_FALLBACK_CSV"),
            ct);
    }

    /// <summary>
    /// Tool: live Åre context statistics — SCB BAS employment plus the Kolada unemployment
    /// KPI. Every field is nullable: when an API does not answer the value is null, never
    /// invented.
    /// </summary>
    public async Task<AreContext> GetAreContextAsync(CancellationToken ct = default)
    {
        RegionalStat? employment = null;
        if (_scb is not null)
        {
            try
            {
                employment = await _scb.GetAreEmploymentAsync(ct);
            }
            catch
            {
                employment = null;
            }
        }

        KoladaStat? unemployment = null;
        if (_kolada is not null)
        {
            unemployment = await _kolada.GetAreKpiAsync(KoladaClient.KpiUnemployment, ct);
        }

        return new AreContext
        {
            MunicipalityCode = "2321",
            MunicipalityName = "Åre",
            Employment = employment,
            Unemployment = unemployment
        };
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
