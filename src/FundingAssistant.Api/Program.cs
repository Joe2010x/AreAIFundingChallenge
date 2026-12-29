using System.Text.Json.Serialization;
using FundingAssistant.Api;
using FundingAssistant.Core.Data;
using FundingAssistant.Core.Domain;
using FundingAssistant.Core.Integrations;
using FundingAssistant.Core.Services;
using FundingAssistant.Core.Tools;

// Load the repo-root .env (gitignored) BEFORE the builder snapshots configuration.
// Adding it as a configuration source is what makes AI_API_KEY visible to IConfiguration;
// setting the process environment afterwards would be too late.
var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvFile();

builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// --- core -------------------------------------------------------------------
var store = FundingStore.FromSeed();
builder.Services.AddSingleton(store);

builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

    return new ScbClient(
        http,
        cfg["SCB_MODE"] ?? "auto",
        cfg["SCB_API_BASE"] ?? "",
        cfg["SCB_FALLBACK_CSV"] ?? "");
});

builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

    // Kolada is open data (no key). Enabled unless explicitly turned off.
    var mode = (cfg["KOLADA_MODE"] ?? "auto").Trim().ToLowerInvariant();

    return new KoladaClient(http, cfg["KOLADA_API_BASE"] ?? KoladaClient.DefaultBaseUrl, mode != "off");
});

builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

    return new AiClient(
        http,
        cfg["AI_BASE_URL"] ?? "https://models.2hero.dev/v1",
        cfg["AI_MODEL"] ?? "deepseek-ai/DeepSeek-V4.1-Flash-1214",
        cfg["AI_API_KEY"] ?? "");
});

builder.Services.AddSingleton(sp => new FundingAssistantService(sp.GetRequiredService<AiClient>()));

builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();

    var tools = new FundingTools(
        sp.GetRequiredService<FundingStore>(),
        sp.GetRequiredService<ScbClient>(),
        sp.GetRequiredService<FundingAssistantService>(),
        sp.GetRequiredService<KoladaClient>());

    // The status report must reflect the same config the clients were built from.
    tools.ConfigureSourceStatus(cfg["SCB_MODE"] ?? "auto", cfg["SCB_FALLBACK_CSV"] ?? "");

    return tools;
});

// --- CORS for the Vite dev server --------------------------------------------
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();

// --- endpoints ----------------------------------------------------------------
app.MapGet("/", () => Results.Ok(new
{
    name = "Åre Funding Intelligence API",
    disclaimer = RoadmapBuilder.Disclaimer
}));

app.MapHealth();
app.MapDashboard();
app.MapBusinesses();
app.MapOpportunities();
app.MapRoadmap();
app.MapAssistant();
app.MapAiEndpoints();

app.Run();

public partial class Program;
