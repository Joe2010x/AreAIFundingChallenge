using System.Text.Json;

namespace FundingAssistant.Core.Integrations;

/// <summary>
/// The live Åre (2321) context panel: one SCB employment figure and one Kolada unemployment
/// figure. Every field is nullable — a missing API answer is shown as absent, not guessed.
/// </summary>
public class AreContext
{
    public string MunicipalityCode { get; set; } = "2321";
    public string MunicipalityName { get; set; } = "Åre";
    public RegionalStat? Employment { get; set; }
    public KoladaStat? Unemployment { get; set; }
}

/// <summary>A Kolada municipal statistic value for Åre (2321).</summary>
public class KoladaStat
{
    public string KpiId { get; set; } = "";
    public string Title { get; set; } = "";
    public int Period { get; set; }
    public double? Value { get; set; }
    public string Municipality { get; set; } = "2321";
    public string MunicipalityName { get; set; } = "Åre";
    public string Source { get; set; } = "Kolada (RKA)";
}

/// <summary>
/// Kolada is the Swedish Association of Local Authorities' (RKA) open statistics API for
/// municipalities: https://api.kolada.se/v3 — free, no key, no registration.
///
/// We use it for a small, real Åre (2321) context panel next to the funding overview,
/// and as an independent live source so the status report is not all-or-nothing on SCB.
///
/// API shape (v3, verified live):
///   GET /v3/municipality/2321          -> Åre
///   GET /v3/kpi/{kpi}                  -> KPI metadata
///   GET /v3/data/kpi/{kpi}/municipality/2321
///       -> { values: [ { kpi, period, municipality, values: [ { gender, value } ] } ] }
/// </summary>
public class KoladaClient
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private readonly bool _enabled;

    public KoladaClient(HttpClient http, string baseUrl, bool enabled)
    {
        _http = http;
        _baseUrl = string.IsNullOrWhiteSpace(baseUrl) ? DefaultBaseUrl : baseUrl.TrimEnd('/');
        _enabled = enabled;
    }

    public const string DefaultBaseUrl = "https://api.kolada.se/v3";

    /// <summary>Unemployment, share (%) of foreign-born 20-64 — verified live for 2321.</summary>
    public const string KpiUnemployment = "N00708";

    /// <summary>True when the client is allowed to call the network.</summary>
    public bool IsEnabled => _enabled;

    /// <summary>
    /// Fetches the latest value of one KPI for Åre (2321). Returns null on any failure so
    /// the caller can show "not available" instead of a guess.
    /// </summary>
    public async Task<KoladaStat?> GetAreKpiAsync(string kpiId, CancellationToken ct = default)
    {
        if (!_enabled) return null;

        try
        {
            var meta = await GetKpiTitleAsync(kpiId, ct);
            var url = $"{_baseUrl}/data/kpi/{Uri.EscapeDataString(kpiId)}/municipality/{ScbClient.MunicipalityAre}";

            using var response = await _http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            return ParseDataResponse(json, kpiId, meta);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Fetches the title of a KPI so the UI can label the number.</summary>
    private async Task<string> GetKpiTitleAsync(string kpiId, CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync($"{_baseUrl}/kpi/{Uri.EscapeDataString(kpiId)}", ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("values", out var values)
                && values.ValueKind == JsonValueKind.Array)
            {
                var first = values.EnumerateArray().FirstOrDefault();
                if (first.ValueKind == JsonValueKind.Object
                    && first.TryGetProperty("title", out var title))
                {
                    return title.GetString() ?? "";
                }
            }
        }
        catch
        {
            // A missing title is not fatal — the number is still real.
        }

        return "";
    }

    /// <summary>Parses the v3 data envelope into the latest period for the KPI.</summary>
    public static KoladaStat? ParseDataResponse(string json, string kpiId, string title = "")
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
        if (!doc.RootElement.TryGetProperty("values", out var values)) return null;
        if (values.ValueKind != JsonValueKind.Array) return null;

        int latestPeriod = 0;
        double? latestValue = null;

        foreach (var entry in values.EnumerateArray())
        {
            if (!entry.TryGetProperty("period", out var periodProp)) continue;
            if (!int.TryParse(periodProp.ToString(), out var period)) continue;
            if (!entry.TryGetProperty("values", out var inner)) continue;
            if (inner.ValueKind != JsonValueKind.Array) continue;

            // Prefer the "T" (total) gender row where present.
            var row = inner.EnumerateArray().FirstOrDefault(v =>
                v.ValueKind == JsonValueKind.Object
                && v.TryGetProperty("gender", out var g)
                && g.GetString() == "T");

            if (row.ValueKind != JsonValueKind.Object) row = inner.EnumerateArray().FirstOrDefault();
            if (row.ValueKind != JsonValueKind.Object) continue;

            double? value = null;
            if (row.TryGetProperty("value", out var vp) && vp.ValueKind == JsonValueKind.Number)
            {
                value = vp.GetDouble();
            }

            if (period > latestPeriod)
            {
                latestPeriod = period;
                latestValue = value;
            }
        }

        if (latestPeriod == 0 || latestValue is null) return null;

        return new KoladaStat
        {
            KpiId = kpiId,
            Title = title,
            Period = latestPeriod,
            Value = latestValue,
            Municipality = ScbClient.MunicipalityAre,
            MunicipalityName = "Åre"
        };
    }
}
