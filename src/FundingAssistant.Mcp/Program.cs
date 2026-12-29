using System.Text.Json;
using System.Text.Json.Serialization;
using FundingAssistant.Core.Data;
using FundingAssistant.Core.Integrations;
using FundingAssistant.Core.Services;
using FundingAssistant.Core.Tools;
using FundingAssistant.Mcp;

// ---------------------------------------------------------------------------
// Åre Funding Intelligence — MCP server (stdio, JSON-RPC 2.0)
//
// Exposes the same FundingTools the REST API uses. No business logic lives here;
// this is a protocol adapter (see docs/decisions.md ADR-003).
// ---------------------------------------------------------------------------

var store = FundingStore.FromSeed();
var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

var scb = new ScbClient(
    http,
    Environment.GetEnvironmentVariable("SCB_MODE") ?? "csv",
    Environment.GetEnvironmentVariable("SCB_API_BASE") ?? "",
    Environment.GetEnvironmentVariable("SCB_FALLBACK_CSV") ?? "");

var ai = new AiClient(
    http,
    Environment.GetEnvironmentVariable("AI_BASE_URL") ?? "https://models.2hero.dev/v1",
    Environment.GetEnvironmentVariable("AI_MODEL") ?? "deepseek-ai/DeepSeek-V4.1-Flash-1214",
    Environment.GetEnvironmentVariable("AI_API_KEY") ?? "");

var assistant = new FundingAssistantService(ai);

var kolada = new KoladaClient(
    http,
    Environment.GetEnvironmentVariable("KOLADA_API_BASE") ?? KoladaClient.DefaultBaseUrl,
    !string.Equals(Environment.GetEnvironmentVariable("KOLADA_MODE"), "off", StringComparison.OrdinalIgnoreCase));

var tools = new FundingTools(store, scb, assistant, kolada);
tools.ConfigureSourceStatus(
    Environment.GetEnvironmentVariable("SCB_MODE") ?? "auto",
    Environment.GetEnvironmentVariable("SCB_FALLBACK_CSV") ?? "");

var options = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Converters = { new JsonStringEnumConverter() }
};

var protocol = new McpProtocol(tools, options);

string? line;
while ((line = Console.ReadLine()) is not null)
{
    if (string.IsNullOrWhiteSpace(line)) continue;

    var response = await protocol.HandleAsync(line);
    if (response is not null)
    {
        Console.WriteLine(JsonSerializer.Serialize(response, options));
        Console.Out.Flush();
    }
}
