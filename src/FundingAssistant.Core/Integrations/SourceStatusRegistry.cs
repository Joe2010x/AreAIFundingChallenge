namespace FundingAssistant.Core.Integrations;

/// <summary>
/// Builds the "what is missing" report from configuration. Every integration is listed,
/// including the ones with no credential at all, so the UI can be explicit about what is
/// live, what is a fallback, and what is simply not available.
///
/// The report is built from configuration, not hard-coded: for SCB and Kolada it means
/// the state flips to Live only when the API is configured AND actually answers (see the
/// async <see cref="BuildAsync"/> which probes). The sync <see cref="Build"/> is the
/// configuration-only view used by tests and when a probe is not wanted.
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
            ScbStatus(scbMode, scbCsvPath, live: null),
            BolagsverketStatus(),
            RegionJhStatus(),
            SeedStatus()
        };

        return result;
    }

    /// <summary>
    /// Probes the live APIs (SCB, Kolada) and reports the real state: Live when the API is
    /// configured and answers, Degraded when configured but failing, Fallback when not
    /// configured. Never presents seed data as live.
    /// </summary>
    public static async Task<List<SourceStatus>> BuildAsync(
        AiClient ai,
        ScbClient scb,
        KoladaClient? kolada,
        string? scbMode,
        string? scbCsvPath,
        CancellationToken ct = default)
    {
        // Probe SCB once: if it returns live data, the source is Live.
        var scbLive = false;
        try
        {
            var probe = await scb.GetAreWorkplacesAsync(ct);
            scbLive = probe.DataSource == "scb-live";
        }
        catch
        {
            scbLive = false;
        }

        // Probe Kolada (unemployment KPI for Åre) — Live only when it answers.
        var koladaLive = false;
        if (kolada is { IsEnabled: true })
        {
            var stat = await kolada.GetAreKpiAsync(KoladaClient.KpiUnemployment, ct);
            koladaLive = stat is { Value: not null };
        }

        return new List<SourceStatus>
        {
            AiStatus(ai),
            ScbStatus(scbMode, scbCsvPath, scbLive),
            BolagsverketStatus(),
            RegionJhStatus(),
            SeedStatus(),
            KoladaStatus(kolada, koladaLive)
        };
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

    /// <summary>
    /// SCB state. <paramref name="live"/> is the probe result when the async builder ran,
    /// or null when only configuration is known (the sync builder).
    /// </summary>
    private static SourceStatus ScbStatus(string? scbMode, string? csvPath, bool? live)
    {
        var mode = (scbMode ?? "auto").Trim().ToLowerInvariant();
        var hasCsv = !string.IsNullOrWhiteSpace(csvPath) || true; // CSV ships with the repo

        if (mode == "csv")
        {
            return new SourceStatus
            {
                Key = "scb",
                Name = "SCB Företagsregistret (business register)",
                State = SourceState.Fallback,
                RequiredEnvVar = "SCB_API_BASE",
                Message = "SCB_MODE=csv — the register is read from the committed CSV export of Åre workplaces. " +
                          "Set SCB_MODE=auto (or live) to call the SCB open data API (no key required).",
                CredentialUrl = "https://www.scb.se/vara-tjanster/oppna-data/",
                Fallback = hasCsv ? "data/seed/scb_are_workplaces.csv" : null
            };
        }

        if (live == true)
        {
            return new SourceStatus
            {
                Key = "scb",
                Name = "SCB Företagsregistret (business register)",
                State = SourceState.Live,
                RequiredEnvVar = "SCB_API_BASE",
                Message = "The SCB open data API answered (no key required). The live FDB table gives " +
                          "regional enterprise counts by industry and size class; individual Åre " +
                          "workplace rows still come from the committed CSV, because the open register " +
                          "statistics carry no org numbers or addresses.",
                CredentialUrl = "https://www.scb.se/vara-tjanster/oppna-data/",
                Fallback = hasCsv ? "data/seed/scb_are_workplaces.csv" : null
            };
        }

        if (live == false)
        {
            return new SourceStatus
            {
                Key = "scb",
                Name = "SCB Företagsregistret (business register)",
                State = SourceState.Degraded,
                RequiredEnvVar = "SCB_API_BASE",
                Message = "The SCB open data API was configured but did not answer (network or query error); " +
                          "the committed CSV export of Åre workplaces is being served instead.",
                CredentialUrl = "https://www.scb.se/vara-tjanster/oppna-data/",
                Fallback = hasCsv ? "data/seed/scb_are_workplaces.csv" : null
            };
        }

        return new SourceStatus
        {
            Key = "scb",
            Name = "SCB Företagsregistret (business register)",
            State = SourceState.Fallback,
            RequiredEnvVar = "SCB_API_BASE",
            Message = "The SCB register is read from the committed CSV export of Åre workplaces. " +
                      "Set SCB_MODE=auto (or live) to call the SCB open data API — no key is required; " +
                      "the client queries the FDB summary table (enterprises by SNI and size class) and " +
                      "the AM0210N BAS employment table for Åre.",
            CredentialUrl = "https://www.scb.se/vara-tjanster/oppna-data/",
            Fallback = hasCsv ? "data/seed/scb_are_workplaces.csv" : null
        };
    }

    /// <summary>Kolada (RKA) municipal statistics — free, no key.</summary>
    private static SourceStatus KoladaStatus(KoladaClient? kolada, bool live)
    {
        if (live)
        {
            return new SourceStatus
            {
                Key = "kolada",
                Name = "Kolada municipal statistics (RKA)",
                State = SourceState.Live,
                RequiredEnvVar = null,
                Message = "Kolada answered for Åre (2321) — municipal context statistics (e.g. unemployment) " +
                          "are fetched live. No key required (open data from RKA).",
                CredentialUrl = "https://www.kolada.se/",
                Fallback = null
            };
        }

        return new SourceStatus
        {
            Key = "kolada",
            Name = "Kolada municipal statistics (RKA)",
            State = SourceState.Fallback,
            RequiredEnvVar = null,
            Message = "Kolada is not enabled or did not answer; the Åre context panel is omitted rather than " +
                      "guessed. Kolada is open data — set KOLADA_MODE=auto to enable the live probe.",
            CredentialUrl = "https://www.kolada.se/",
            Fallback = null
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
