using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace FundingAssistant.Core.Integrations;

/// <summary>
/// 2Hero (OpenAI-compatible) chat completions client.
///
/// The model is used for prose only — explanations and application drafts. It is never
/// asked to decide eligibility or compute a score (see ADR-001).
///
/// When no API key is configured the client returns <c>Available = false</c> and the API
/// answers with a deterministic template instead of failing.
/// </summary>
public class AiClient
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;
    private readonly string _model;
    private readonly string _apiKey;

    public AiClient(HttpClient http, string baseUrl, string model, string apiKey)
    {
        _http = http;
        _baseUrl = (baseUrl ?? "https://models.2hero.dev/v1").TrimEnd('/');
        _model = model ?? "deepseek-ai/DeepSeek-V4.1-Flash-1214";
        _apiKey = apiKey ?? "";
    }

    public bool Available => !string.IsNullOrWhiteSpace(_apiKey);
    public string Model => _model;

    /// <summary>Lists the models the provider offers (GET /v1/models).</summary>
    public async Task<string> ListModelsAsync(CancellationToken ct = default)
    {
        if (!Available) return "{\"error\":\"AI_API_KEY is not configured\"}";

        using var req = new HttpRequestMessage(HttpMethod.Get, _baseUrl + "/models");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

        using var res = await _http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadAsStringAsync(ct);
    }

    /// <summary>Single chat completion. Returns the assistant message content.</summary>
    public async Task<string> ChatAsync(
        string system,
        string user,
        double temperature = 0.2,
        CancellationToken ct = default)
    {
        if (!Available) throw new InvalidOperationException("AI_API_KEY is not configured.");

        var payload = new
        {
            model = _model,
            temperature,
            messages = new[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, _baseUrl + "/chat/completions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        res.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(body);
        var content = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return content ?? "";
    }
}
