using FundingAssistant.Core.Integrations;

namespace FundingAssistant.Api;

public static class AiEndpoints
{
    public static void MapAiEndpoints(this WebApplication app)
    {
        // Reports whether the AI key is configured — never reveals the key itself.
        app.MapGet("/api/ai/status", (AiClient ai) => Results.Ok(new
        {
            configured = ai.Available,
            model = ai.Model,
            note = ai.Available
                ? "AI explanations and drafts are enabled."
                : "AI_API_KEY is not configured — the API returns deterministic templates instead."
        }));

        // Lists the provider's models (proxied so the key never reaches the browser).
        app.MapGet("/api/ai/models", async (AiClient ai, CancellationToken ct) =>
        {
            if (!ai.Available) return Results.Ok(new { error = "AI_API_KEY is not configured" });
            var json = await ai.ListModelsAsync(ct);
            return Results.Content(json, "application/json");
        });
    }
}
