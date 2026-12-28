using FundingAssistant.Core.Domain;

namespace FundingAssistant.Core.Data;

/// <summary>
/// The single in-process store. Backed by the seeded data; the same interface shape
/// would be implemented by an EF Core repository when Postgres persistence is enabled.
/// </summary>
public class FundingStore
{
    public SeedData Seed { get; }
    public string SeedDirectory { get; }

    public FundingStore(SeedData seed, string seedDirectory)
    {
        Seed = seed;
        SeedDirectory = seedDirectory;
    }

    public static FundingStore FromSeed(string? seedDirectory = null)
    {
        var dir = seedDirectory ?? Environment.GetEnvironmentVariable("FUNDING_SEED_DIR") ?? SeedLoader.FindSeedDirectory();
        return new FundingStore(SeedLoader.Load(dir), dir);
    }

    public IReadOnlyList<FundingOpportunity> Opportunities => Seed.Opportunities;
    public IReadOnlyList<FundingRecord> FundingRecords => Seed.FundingRecords;
    public IReadOnlyList<Business> Businesses => Seed.Businesses;
    public IReadOnlyList<Workplace> Workplaces => Seed.Workplaces;
    public IReadOnlyList<Source> Sources => Seed.Sources;

    public FundingOpportunity? FindOpportunity(string id) =>
        Seed.Opportunities.FirstOrDefault(o => o.Id == id);

    public Business? FindBusiness(string orgNumber) =>
        Seed.Businesses.FirstOrDefault(b => b.OrgNumber == orgNumber);

    public Source? FindSource(string id) =>
        Seed.Sources.FirstOrDefault(s => s.Id == id);

    public IEnumerable<FundingRecord> RecordsFor(string orgNumber) =>
        Seed.FundingRecords.Where(r => r.OrgNumber == orgNumber);

    public IEnumerable<FundingRecord> RecordsForYear(int year) =>
        Seed.FundingRecords.Where(r => r.Year == year);

    /// <summary>Published aggregate for 2025 — reproduced exactly as the source states it.</summary>
    public const decimal ConfirmedSupport2025Sek = 12_847_327m;
    public const int ConfirmedSupport2025AwardDecisions = 15;
}
