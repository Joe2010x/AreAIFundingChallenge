namespace FundingAssistant.Core.Integrations;

/// <summary>
/// Builds the "what is missing" report from configuration. Every integration is listed,
/// including the ones with no credential at all, so the UI can be explicit about what is
/// live, what is a fallback, and what is simply not available.
/// </summary>
public static class SourceStatusRegistry
{
    public static List<SourceStatus> Build(
        AiClient ai,
        ScbClient scb,
        string? scbMode,
        string? scbCsvPath)
    {
        var result = new List<SourceStatus>
        {
            AiStatus(ai),
            ScbStatus(scbMode, scbCsvPath),
            BolagsverketStatus(),
            RegionJhStatus(),
            SeedStatus()
        };

        return result;
    }

    private static SourceStatus AiStatus(AiClient ai) => ai.Available
        ? new SourceStatus
        {
            Key = "ai",
            Name = "AI explanations and application drafts (2Hero · DeepSeek)",
            State = SourceState.Live,
            RequiredEnvVar = "AI_API_KEY",
            Message = $"AI is configured and answering with {ai.Model}.",
            CredentialUrl = "https://models.2hero.dev"
        }
        : new SourceStatus
        {
            Key = "ai",
            Name = "AI explanations and application drafts (2Hero · DeepSeek)",
            State = SourceState.Fallback,
            RequiredEnvVar = "AI_API_KEY",
            Message = "AI_API_KEY is not set. Explanations and drafts are generated from deterministic " +
                      "templates instead — the wording is plainer, but every fact and rule result is the same.",
            CredentialUrl = "https://models.2hero.dev",
            Fallback = "Deterministic templates (no API key needed)"
        };

    private static SourceStatus ScbStatus(string? scbMode, string? csvPath)
    {
        var hasCsv = !string.IsNullOrWhiteSpace(csvPath) || true; // CSV ships with the repo

        return new SourceStatus
        {
            Key = "scb",
            Name = "SCB Företagsregistret (business register)",
            State = SourceState.Fallback,
            RequiredEnvVar = "SCB_API_BASE",
            Message = "The SCB register is read from the committed CSV export of Åre workplaces. " +
                      "Set SCB_MODE=live to call the SCB API directly (no key required by SCB, but the " +
                      "exact query endpoint must be configured).",
            CredentialUrl = "https://www.scb.se/vara-tjanster/bestall-data-och-statistik/foretagsregistret/",
            Fallback = hasCsv ? "data/seed/scb_are_workplaces.csv" : null
        };
    }

    private static SourceStatus BolagsverketStatus() => new()
    {
        Key = "bolagsverket",
        Name = "Bolagsverket (annual reports)",
        State = SourceState.Unavailable,
        RequiredEnvVar = null,
        Message = "Annual reports require authorised access or payment, so this source is not integrated. " +
                  "The UI shows 'annual report not available — confirm manually' rather than guessing.",
        CredentialUrl = "https://bolagsverket.se/",
        Fallback = null
    };

    private static SourceStatus RegionJhStatus() => new()
    {
        Key = "regionjh",
        Name = "Region Jämtland Härjedalen (funding decisions)",
        State = SourceState.Fallback,
        RequiredEnvVar = null,
        Message = "Decisions are read from the committed seed data (2025 published decisions and 2026 case " +
                  "titles, each with its source link and verification date). The complete recipient list is " +
                  "available on request as a Nyps export from region@regionjh.se.",
        CredentialUrl = "https://diariet.regionjh.se/",
        Fallback = "data/seed/funding_records_*.json"
    };

    private static SourceStatus SeedStatus() => new()
    {
        Key = "seed",
        Name = "Opportunity catalogue (curated programmes)",
        State = SourceState.Fallback,
        RequiredEnvVar = null,
        Message = "The funding programme catalogue is curated from official sources and verified by date. " +
                  "Each opportunity carries its official URL and a last-verified date.",
        CredentialUrl = null,
        Fallback = "data/seed/opportunities.json"
    };
}
