using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Integrations;
using FundingAssistant.Core.Matching;

namespace FundingAssistant.Core.Services;

/// <summary>
/// The "AI Funding Assistant" layer: explanations and application drafts.
///
/// Guard rails baked into every prompt: guidance only, use only the supplied data,
/// mark unknowns explicitly, never assert eligibility the rules did not establish.
/// When the AI key is missing we return a deterministic template rather than an error.
/// </summary>
public class FundingAssistantService
{
    private readonly AiClient _ai;

    public FundingAssistantService(AiClient ai) => _ai = ai;

    /// <summary>The underlying AI client — exposed so status reporting can inspect it.</summary>
    public AiClient Ai => _ai;

    public const string GuardPreamble =
        "You are a funding guidance assistant for small businesses in Åre, Sweden. " +
        "You are NOT a funding decision-maker. Rules:\n" +
        "1. Use only the data provided. Never invent amounts, deadlines or criteria.\n" +
        "2. If a value is missing or marked UNKNOWN, say it must be confirmed — never assume it.\n" +
        "3. Never state that the business is eligible unless the provided rule results say PASS for every rule.\n" +
        "4. Always refer to the official source URL provided.\n" +
        "5. Keep it short and actionable.";

    public async Task<ExplainResponse> ExplainAsync(
        Profile profile, FundingOpportunity opportunity, Match match, CancellationToken ct = default)
    {
        if (!_ai.Available)
        {
            return new ExplainResponse
            {
                Text = Templates.Explanation(profile, opportunity, match),
                Source = "template"
            };
        }

        var text = await _ai.ChatAsync(GuardPreamble, Templates.ExplainPrompt(profile, opportunity, match), 0.2, ct);
        return new ExplainResponse { Text = text, Source = "ai", Model = _ai.Model };
    }

    public async Task<DraftResponse> DraftApplicationAsync(
        Profile profile, FundingOpportunity opportunity, Match match, CancellationToken ct = default)
    {
        if (!_ai.Available)
        {
            return new DraftResponse
            {
                Text = Templates.Draft(profile, opportunity),
                Source = "template"
            };
        }

        var text = await _ai.ChatAsync(GuardPreamble, Templates.DraftPrompt(profile, opportunity, match), 0.3, ct);
        return new DraftResponse { Text = text, Source = "ai", Model = _ai.Model };
    }
}

public class ExplainResponse
{
    public string Text { get; set; } = "";
    public string Source { get; set; } = "template";
    public string? Model { get; set; }
}

public class DraftResponse
{
    public string Text { get; set; } = "";
    public string Source { get; set; } = "template";
    public string? Model { get; set; }
}
