using System.Text.Json;
using System.Text.Json.Nodes;
using FundingAssistant.Core.Services;
using FundingAssistant.Core.Tools;

namespace FundingAssistant.Mcp;

/// <summary>
/// Minimal MCP server over stdio: initialize, tools/list, tools/call (JSON-RPC 2.0).
/// Deliberately dependency-free — hand-rolled against the spec so the build cannot break
/// on a preview SDK during a hackathon. No business logic lives here (ADR-003).
/// </summary>
public partial class McpProtocol
{
    private readonly FundingTools _tools;
    private readonly JsonSerializerOptions _json;

    public const string ProtocolVersion = "2024-11-05";

    public McpProtocol(FundingTools tools, JsonSerializerOptions json)
    {
        _tools = tools;
        _json = json;
    }

    public async Task<object?> HandleAsync(string line)
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(line);
        }
        catch (JsonException)
        {
            return Error(null, -32700, "Parse error");
        }

        if (node is null) return Error(null, -32700, "Parse error");

        var method = node["method"]?.GetValue<string>();
        var id = node["id"];
        var parameters = node["params"] as JsonObject;

        if (method is null) return null; // notification

        try
        {
            return method switch
            {
                "initialize" => Result(id, new
                {
                    protocolVersion = ProtocolVersion,
                    capabilities = new { tools = new { } },
                    serverInfo = new { name = "are-funding-intelligence", version = "0.1.0" },
                    instructions = RoadmapBuilder.Disclaimer
                }),

                "tools/list" => Result(id, new { tools = ToolDefinitions() }),

                "tools/call" => await CallToolAsync(id, parameters),

                "notifications/initialized" => null,

                _ => Error(id, -32601, $"Method not found: {method}")
            };
        }
        catch (Exception ex)
        {
            return Error(id, -32603, ex.Message);
        }
    }

    private async Task<object?> CallToolAsync(JsonNode? id, JsonObject? parameters)
    {
        var name = parameters?["name"]?.GetValue<string>();
        var args = parameters?["arguments"] as JsonObject ?? new JsonObject();

        if (string.IsNullOrWhiteSpace(name)) return Error(id, -32602, "Missing tool name");

        var text = await DispatchAsync(name, args);

        return Result(id, new
        {
            content = new[] { new { type = "text", text } },
            isError = false
        });
    }

    private string Json(object? payload) => JsonSerializer.Serialize(payload, _json);

    private static object Result(JsonNode? id, object result) => new
    {
        jsonrpc = "2.0",
        id = id?.DeepClone(),
        result
    };

    private static object Error(JsonNode? id, int code, string message) => new
    {
        jsonrpc = "2.0",
        id = id?.DeepClone(),
        error = new { code, message }
    };
}
