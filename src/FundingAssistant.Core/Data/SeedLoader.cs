using System.Text.Json;
using System.Text.Json.Serialization;
using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Data;

/// <summary>
/// Loads the committed seed data (data/seed/*.json) into the in-memory store.
/// The JSON is the single source of truth for the numbers we publish — tests assert
/// against it so nobody silently edits history.
/// </summary>
public class SeedData
{
    public List<Source> Sources { get; set; } = new();
    public List<Business> Businesses { get; set; } = new();
    public List<Workplace> Workplaces { get; set; } = new();
    public List<FundingRecord> FundingRecords { get; set; } = new();
    public List<FundingOpportunity> Opportunities { get; set; } = new();
}

public static class SeedLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Walk up from the assembly location to find the repository's data/seed folder.</summary>
    public static string FindSeedDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "data", "seed");
            if (Directory.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not find data/seed. Set FUNDING_SEED_DIR to the seed directory.");
    }

    public static SeedData Load(string? seedDirectory = null)
    {
        var dir = seedDirectory ?? Environment.GetEnvironmentVariable("FUNDING_SEED_DIR") ?? FindSeedDirectory();

        var data = new SeedData
        {
            Sources = Read<List<Source>>(dir, "sources.json"),
            FundingRecords = Read<List<FundingRecord>>(dir, "funding_records_2025_confirmed.json"),
            Opportunities = Read<List<FundingOpportunity>>(dir, "opportunities.json")
        };

        data.FundingRecords.AddRange(Read<List<FundingRecord>>(dir, "funding_records_other.json"));
        data.Workplaces = ReadCsv(Path.Combine(dir, "scb_are_workplaces.csv"));

        // Business rows are derived from the workplace CSV (one business per org number).
        data.Businesses = data.Workplaces
            .GroupBy(w => w.BusinessOrgNumber)
            .Select(g => new Business
            {
                OrgNumber = g.Key,
                CompanyName = g.First().CompanyName,
                LegalForm = g.First().LegalForm,
                MunicipalityCode = g.First().MunicipalityCode,
                SniCode = g.First().SniCode,
                Employees = g.First().Employees,
                SourceId = "src-scb-foretagsregistret",
                Workplaces = g.ToList()
            })
            .ToList();

        return data;
    }

    private static T Read<T>(string dir, string file)
    {
        var path = Path.Combine(dir, file);
        if (!File.Exists(path)) return Activator.CreateInstance<T>();

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<T>(json, Options) ?? Activator.CreateInstance<T>();
    }

    /// <summary>Minimal CSV reader for the SCB fallback file (no external dependency).</summary>
    private static List<Workplace> ReadCsv(string path)
    {
        var list = new List<Workplace>();
        if (!File.Exists(path)) return list;

        var lines = File.ReadAllLines(path);
        if (lines.Length < 2) return list;

        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var cols = lines[i].Split(',');
            if (cols.Length < 8) continue;

            list.Add(new Workplace
            {
                Id = "wp-" + cols[4],
                BusinessOrgNumber = cols[0],
                CompanyName = cols[1],
                LegalForm = cols[2],
                MunicipalityCode = cols[3],
                WorkplaceId = cols[4],
                SniCode = cols[5],
                Address = cols[6],
                Employees = int.TryParse(cols[7], out var e) ? e : null,
                SourceId = "src-scb-foretagsregistret"
            });
        }

        return list;
    }
}
