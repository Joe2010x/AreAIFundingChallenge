using System.Text.Json;
using FundingAssistant.Core.Data;
using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Integrations;

/// <summary>Result of a SCB lookup, including which path answered.</summary>
public class ScbResult
{
    public List<Workplace> Workplaces { get; set; } = new();
    /// <summary>"scb-live" | "scb-csv" | "scb-live-failed"</summary>
    public string DataSource { get; set; } = "scb-csv";
    public string? Warning { get; set; }
}

/// <summary>
/// SCB Företagsregistret client.
///
/// SCB_MODE:
///   live  — only the API (fail loudly if unavailable)
///   csv   — only the committed CSV fallback
///   auto  — try the API, fall back to CSV, and say which one answered
///
/// The response always reports its data source: a demo must never silently present
/// stale CSV as live data.
/// </summary>
public class ScbClient
{
    private readonly HttpClient _http;
    private readonly string _mode;
    private readonly string _apiBase;
    private readonly string _csvPath;

    public ScbClient(HttpClient http, string mode, string apiBase, string csvPath)
    {
        _http = http;
        _mode = (mode ?? "auto").Trim().ToLowerInvariant();
        _apiBase = apiBase ?? "";
        _csvPath = csvPath ?? "";
    }

    public const string MunicipalityAre = "2321";

    public async Task<ScbResult> GetAreWorkplacesAsync(CancellationToken ct = default)
    {
        if (_mode == "csv")
        {
            return CsvResult(null);
        }

        if (!string.IsNullOrWhiteSpace(_apiBase))
        {
            try
            {
                var live = await FetchLiveAsync(ct);
                if (live.Count > 0)
                {
                    return new ScbResult { Workplaces = live, DataSource = "scb-live" };
                }
            }
            catch (Exception ex) when (_mode == "auto")
            {
                return CsvResult("SCB live API unavailable (" + ex.GetType().Name + "); served the CSV fallback.");
            }
        }

        if (_mode == "live")
        {
            return new ScbResult { DataSource = "scb-live-failed", Warning = "SCB live API returned no data." };
        }

        return CsvResult(null);
    }

    /// <summary>
    /// Calls the SCB API. The exact query shape is configurable so we can adapt to SCB's
    /// documented endpoint without touching call sites. When the API cannot express a
    /// filter (e.g. workplace municipality), the caller falls back to CSV.
    /// </summary>
    private async Task<List<Workplace>> FetchLiveAsync(CancellationToken ct)
    {
        var url = _apiBase.TrimEnd('/') + "/" + MunicipalityAre;
        using var response = await _http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var parsed = ParseScbJson(json);
        return parsed;
    }

    /// <summary>Parses the SCB response into workplaces, filtering on workplace municipality.</summary>
    public static List<Workplace> ParseScbJson(string json)
    {
        var result = new List<Workplace>();

        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return result;

        var index = 0;
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            index++;
            var orgNumber = GetString(item, "orgNumber", "organisationsnummer", "OrgNr");
            var name = GetString(item, "companyName", "namn", "Företagsnamn");
            var municipality = GetString(item, "municipalityCode", "kommunkod");

            if (string.IsNullOrWhiteSpace(orgNumber) || string.IsNullOrWhiteSpace(name)) continue;

            // Filter on workplace municipality per the brief (not registered address).
            if (!string.IsNullOrWhiteSpace(municipality) && municipality != MunicipalityAre) continue;

            result.Add(new Workplace
            {
                Id = "scb-" + index,
                BusinessOrgNumber = orgNumber,
                CompanyName = name,
                LegalForm = GetString(item, "legalForm", "Företagsform") ?? "AB",
                MunicipalityCode = string.IsNullOrWhiteSpace(municipality) ? MunicipalityAre : municipality,
                WorkplaceId = GetString(item, "workplaceId", "arbetsställe") ?? "",
                SniCode = GetString(item, "industryCode", "sni", "SNI") ?? "",
                Address = GetString(item, "address", "adress") ?? "",
                Employees = GetInt(item, "employees", "anställda"),
                SourceId = "src-scb-foretagsregistret"
            });
        }

        return result;
    }

    private ScbResult CsvResult(string? warning)
    {
        var workplaces = SeedLoader.Load().Workplaces;
        return new ScbResult
        {
            Workplaces = workplaces,
            DataSource = "scb-csv",
            Warning = warning
        };
    }

    private static string? GetString(JsonElement item, params string[] names)
    {
        foreach (var n in names)
        {
            if (item.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String)
            {
                return v.GetString();
            }
        }
        return null;
    }

    private static int? GetInt(JsonElement item, params string[] names)
    {
        foreach (var n in names)
        {
            if (!item.TryGetProperty(n, out var v)) continue;
            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i)) return i;
            if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out var s)) return s;
        }
        return null;
    }
}
