using System.Net.Http.Json;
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
    /// <summary>
    /// Live register statistics from the FDB table (enterprises by SNI and size class).
    /// Null when the live API was not used. Aggregates only — never individual companies.
    /// </summary>
    public List<EnterpriseStat>? LiveStats { get; set; }
}

/// <summary>One row of the SCB FDB enterprise statistics: count by industry and size class.</summary>
public class EnterpriseStat
{
    public string SniCode { get; set; } = "";
    /// <summary>SCB size class code, e.g. SGR0 = 0 employees, SGR1 = 1-4 employees.</summary>
    public string SizeClass { get; set; } = "";
    public int Year { get; set; }
    public int Count { get; set; }
}

/// <summary>A single live regional statistic (e.g. BAS employment for Åre).</summary>
public class RegionalStat
{
    public string MunicipalityCode { get; set; } = "";
    public string MunicipalityName { get; set; } = "";
    public string Metric { get; set; } = "";
    public string Period { get; set; } = "";
    public int Value { get; set; }
    public string Source { get; set; } = "";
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

    /// <summary>
    /// SCB's open data API (api.scb.se/OV0104/v1/doris) is queried by POSTing a JSON query
    /// to a *table* path; a GET on a path returns that path's metadata (or a folder
    /// listing). The default base is the Statistical Business Register (NV0101) folder.
    /// </summary>
    public const string DefaultApiBase = "https://api.scb.se/OV0104/v1/doris/sv/ssd/START/NV/NV0101";

    /// <summary>Table NV0101/FDBR07N: enterprises (FDB) by SNI 2007 and size class, 2008-2025.</summary>
    public const string TableEnterprises = "FDBR07N";

    /// <summary>Table AM0210N/NTAM0210A: BAS employment by region and month (used for Åre 2321).</summary>
    public const string TableEmployment = "NTAM0210A";

    /// <summary>
    /// The SCB FDB statistics are aggregates by industry and size class. They carry no
    /// org numbers and no workplace addresses, so they cannot replace the committed CSV
    /// of Åre workplaces — but they are a verified live signal that the register is
    /// reachable and current. Individual companies still come from the CSV.
    /// </summary>
    public async Task<ScbResult> GetAreWorkplacesAsync(CancellationToken ct = default)
    {
        if (_mode == "csv")
        {
            return CsvResult(null);
        }

        var baseUrl = string.IsNullOrWhiteSpace(_apiBase) ? DefaultApiBase : _apiBase;

        // 1) Probe the live register: a single point query that proves the API answers.
        List<EnterpriseStat>? stats = null;
        string? liveError = null;

        try
        {
            stats = await FetchEnterpriseStatsAsync(baseUrl, ct);
        }
        catch (Exception ex)
        {
            liveError = ex.GetType().Name + ": " + ex.Message;
        }

        if (stats is { Count: > 0 })
        {
            // Live answered. Individual workplaces still come from the CSV, and the
            // response says so explicitly (a demo must never pass CSV off as live data).
            var csv = SeedLoader.Load().Workplaces;
            return new ScbResult
            {
                Workplaces = csv,
                DataSource = "scb-live",
                Warning = "SCB live API answered with regional register statistics; individual " +
                          "workplace rows are still served from the committed CSV because the " +
                          "open FDB statistics carry no org numbers or addresses.",
                LiveStats = stats
            };
        }

        if (_mode == "live")
        {
            return new ScbResult
            {
                DataSource = "scb-live-failed",
                Warning = "SCB live API returned no data. " + (liveError ?? "No rows in the query.")
            };
        }

        return CsvResult(liveError is null
            ? null
            : "SCB live API unavailable (" + liveError + "); served the CSV fallback.");
    }

    /// <summary>
    /// POSTs a query to the FDB table and returns the number of enterprises in the
    /// latest year, split by size class, for the Åre-relevant industries.
    /// </summary>
    private async Task<List<EnterpriseStat>> FetchEnterpriseStatsAsync(string baseUrl, CancellationToken ct)
    {
        var url = baseUrl.TrimEnd('/') + "/" + TableEnterprises;

        // Industries that matter for Åre: all (A-U), accommodation & food (55),
        // travel/tourism (79), agriculture (01, 02).
        var query = new
        {
            query = new object[]
            {
                new
                {
                    code = "SNI2007",
                    selection = new { filter = "item", values = new[] { "A-U", "55", "79", "01", "02" } }
                },
                new
                {
                    code = "Storleksklass",
                    selection = new { filter = "all", values = new[] { "*" } }
                },
                new
                {
                    code = "Tid",
                    selection = new { filter = "item", values = new[] { "2025" } }
                }
            },
            response = new { format = "json" }
        };

        using var response = await _http.PostAsJsonAsync(url, query, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        return ParseFdbResponse(json);
    }

    /// <summary>
    /// Parses an FDB table response (<c>columns</c> + <c>data</c> with <c>key</c>/<c>values</c>)
    /// into enterprise statistics. Returns an empty list for anything unexpected.
    /// </summary>
    public static List<EnterpriseStat> ParseFdbResponse(string json)
    {
        var result = new List<EnterpriseStat>();

        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object) return result;
        if (!doc.RootElement.TryGetProperty("data", out var data)) return result;
        if (data.ValueKind != JsonValueKind.Array) return result;

        // Column order: [SNI2007, Storleksklass, Tid, count]
        foreach (var row in data.EnumerateArray())
        {
            if (!row.TryGetProperty("key", out var key) || key.ValueKind != JsonValueKind.Array) continue;
            if (!row.TryGetProperty("values", out var values) || values.ValueKind != JsonValueKind.Array) continue;

            var keys = key.EnumerateArray().Select(k => k.GetString() ?? "").ToArray();
            if (keys.Length < 3) continue;

            var countRaw = values.EnumerateArray().FirstOrDefault().GetString();
            if (!int.TryParse(countRaw, out var count)) continue;

            result.Add(new EnterpriseStat
            {
                SniCode = keys[0],
                SizeClass = keys[1],
                Year = int.TryParse(keys[2], out var y) ? y : 0,
                Count = count
            });
        }

        return result;
    }

    /// <summary>
    /// Live regional employment for Åre (2321) from the SCB BAS table (AM0210N/NTAM0210A).
    /// Returns null when the live API is off or fails — the caller shows "not available".
    /// </summary>
    public async Task<RegionalStat?> GetAreEmploymentAsync(CancellationToken ct = default)
    {
        if (_mode == "csv") return null;

        var baseUrl = string.IsNullOrWhiteSpace(_apiBase)
            ? "https://api.scb.se/OV0104/v1/doris/sv/ssd/START/AM/AM0210/AM0210N"
            : _apiBase.TrimEnd('/');

        // If SCB_API_BASE points at the NV0101 folder, derive the AM table sibling path.
        if (baseUrl.EndsWith("NV0101", StringComparison.OrdinalIgnoreCase))
        {
            baseUrl = baseUrl[..^"NV0101".Length].TrimEnd('/') + "/AM/AM0210/AM0210N";
        }

        var url = baseUrl + "/" + TableEmployment;

        var query = new
        {
            query = new object[]
            {
                new
                {
                    code = "Region",
                    selection = new { filter = "item", values = new[] { MunicipalityAre } }
                },
                new
                {
                    code = "Tid",
                    selection = new { filter = "all", values = new[] { "*" } }
                }
            },
            response = new { format = "json" }
        };

        try
        {
            using var response = await _http.PostAsJsonAsync(url, query, ct);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(ct);
            return ParseBasResponse(json);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Parses a BAS response into the latest Åre employment observation.</summary>
    public static RegionalStat? ParseBasResponse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
        if (!doc.RootElement.TryGetProperty("data", out var data)) return null;
        if (data.ValueKind != JsonValueKind.Array) return null;

        string? latestPeriod = null;
        int? latestValue = null;

        foreach (var row in data.EnumerateArray())
        {
            if (!row.TryGetProperty("key", out var key) || key.ValueKind != JsonValueKind.Array) continue;
            if (!row.TryGetProperty("values", out var values) || values.ValueKind != JsonValueKind.Array) continue;

            var keys = key.EnumerateArray().Select(k => k.GetString() ?? "").ToArray();
            if (keys.Length < 2) continue;

            var period = keys[1];
            var valueRaw = values.EnumerateArray().FirstOrDefault().GetString();
            if (!int.TryParse(valueRaw, out var value)) continue;

            if (latestPeriod is null || string.CompareOrdinal(period, latestPeriod) > 0)
            {
                latestPeriod = period;
                latestValue = value;
            }
        }

        if (latestPeriod is null || latestValue is null) return null;

        return new RegionalStat
        {
            MunicipalityCode = MunicipalityAre,
            MunicipalityName = "Åre",
            Metric = "Employed (BAS, number)",
            Period = latestPeriod,
            Value = latestValue.Value,
            Source = "SCB AM0210N/NTAM0210A"
        };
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
