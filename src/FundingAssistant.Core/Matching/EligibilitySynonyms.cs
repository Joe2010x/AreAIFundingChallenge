namespace FundingAssistant.Core.Matching;

/// <summary>
/// Synonym maps so "hospitality" finds a "tourism" programme and "Åre" satisfies "Jämtland".
/// Matching is deliberately conservative: unknown input never matches.
/// </summary>
internal static class EligibilitySynonyms
{
    // Åre sits in Jämtland county.
    internal static readonly Dictionary<string, string[]> LocationGroups = new(StringComparer.OrdinalIgnoreCase)
    {
        ["jamtland"] = new[]
        {
            "jämtland", "jamtland", "åre", "are", "krokom", "strömsund", "berg",
            "härjedalen", "harjedalen", "ragunda", "bräcke", "bracke", "östersund", "ostersund"
        }
    };

    internal static readonly Dictionary<string, string[]> IndustryGroups = new(StringComparer.OrdinalIgnoreCase)
    {
        ["tourism"] = new[]
        {
            "tourism", "hospitality", "hotel", "hotell", "restaurant", "restaurang",
            "accommodation", "lodging", "ski", "fjäll", "fjall", "visitor"
        },
        ["hospitality"] = new[]
        {
            "tourism", "hospitality", "hotel", "hotell", "restaurant", "restaurang",
            "accommodation", "lodging"
        },
        ["agriculture"] = new[]
        {
            "agriculture", "farming", "jordbruk", "skogsbruk", "forestry", "rural"
        },
        ["small_business"] = new[] { "small", "sme", "startup", "start-up", "small_business" }
    };

    internal static bool LocationMatches(string actual, string required)
    {
        if (actual.Contains(required, StringComparison.OrdinalIgnoreCase)) return true;

        // National / EU-wide programmes accept any location in that scope.
        if (required.Equals("Sweden", StringComparison.OrdinalIgnoreCase) ||
            required.Equals("Sverige", StringComparison.OrdinalIgnoreCase) ||
            required.Equals("EU", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var (key, members) in LocationGroups)
        {
            var requiredIsGroup =
                required.Contains(key, StringComparison.OrdinalIgnoreCase) ||
                members.Any(m => required.Contains(m, StringComparison.OrdinalIgnoreCase));

            if (!requiredIsGroup) continue;

            if (members.Any(m => actual.Contains(m, StringComparison.OrdinalIgnoreCase))) return true;
        }

        return false;
    }

    internal static bool IndustryMatches(string actual, IEnumerable<string> wanted)
    {
        var wantedList = wanted.ToList();

        if (wantedList.Any(w => actual.Contains(w, StringComparison.OrdinalIgnoreCase))) return true;

        foreach (var w in wantedList)
        {
            if (IndustryGroups.TryGetValue(w, out var synonyms) &&
                synonyms.Any(s => actual.Contains(s, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            // The requested token may itself be a synonym inside another group.
            foreach (var (groupKey, groupMembers) in IndustryGroups)
            {
                if (groupKey.Equals(w, StringComparison.OrdinalIgnoreCase)) continue;
                if (!groupMembers.Contains(w, StringComparer.OrdinalIgnoreCase)) continue;

                if (groupMembers.Any(s => actual.Contains(s, StringComparison.OrdinalIgnoreCase))) return true;
            }
        }

        return false;
    }
}
