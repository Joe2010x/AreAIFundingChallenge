using System.Net;
using System.Text;
using FundingAssistant.Core.Integrations;
using Xunit;

namespace FundingAssistant.Tests;

/// <summary>
/// Kolada is the free RKA municipal statistics API. These tests pin the response parsing
/// (v3 envelope, latest period, "T" gender row) and the "disabled means no network call"
/// behaviour.
/// </summary>
public class KoladaClientTests
{
    private const string DataJson = """
    {
      "values": [
        {
          "kpi": "N00708",
          "period": 2024,
          "municipality": "2321",
          "values": [ { "gender": "T", "count": 1, "status": "", "value": 7.2, "isdeleted": false } ]
        },
        {
          "kpi": "N00708",
          "period": 2025,
          "municipality": "2321",
          "values": [ { "gender": "T", "count": 1, "status": "", "value": 7.6, "isdeleted": false } ]
        }
      ],
      "count": 2
    }
    """;

    private const string KpiMetaJson = """
    { "values": [ { "id": "N00708", "title": "Arbetslöshet någon gång under året" } ], "count": 1 }
    """;

    [Fact]
    public void V3_response_is_parsed_to_the_latest_period()
    {
        var stat = KoladaClient.ParseDataResponse(DataJson, "N00708", "Unemployment");

        Assert.NotNull(stat);
        Assert.Equal("N00708", stat!.KpiId);
        Assert.Equal(2025, stat.Period);
        Assert.Equal(7.6, stat.Value);
        Assert.Equal("2321", stat.Municipality);
        Assert.Equal("Unemployment", stat.Title);
    }

    [Fact]
    public async Task Disabled_client_makes_no_network_call()
    {
        // A handler that would throw if it were ever called.
        var handler = new ThrowingHandler();
        var client = new KoladaClient(new HttpClient(handler), KoladaClient.DefaultBaseUrl, enabled: false);

        var stat = await client.GetAreKpiAsync(KoladaClient.KpiUnemployment);

        Assert.Null(stat);
    }

    [Fact]
    public async Task Enabled_client_reads_title_and_value_from_the_api()
    {
        var handler = new RoutingHandler(
            kpiMetaJson: KpiMetaJson,
            dataJson: DataJson);
        var client = new KoladaClient(new HttpClient(handler), KoladaClient.DefaultBaseUrl, enabled: true);

        var stat = await client.GetAreKpiAsync(KoladaClient.KpiUnemployment);

        Assert.NotNull(stat);
        Assert.Equal(7.6, stat!.Value);
        Assert.Equal(2025, stat.Period);
        Assert.Equal("Arbetslöshet någon gång under året", stat.Title);
    }

    [Fact]
    public async Task A_failing_api_returns_null_not_a_guess()
    {
        var handler = new RoutingHandler(kpiMetaJson: "{}", status: HttpStatusCode.ServiceUnavailable);
        var client = new KoladaClient(new HttpClient(handler), KoladaClient.DefaultBaseUrl, enabled: true);

        var stat = await client.GetAreKpiAsync(KoladaClient.KpiUnemployment);

        Assert.Null(stat);
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Network must not be called when Kolada is disabled.");
    }

    private sealed class RoutingHandler : HttpMessageHandler
    {
        private readonly string _kpiMetaJson;
        private readonly string _dataJson;
        private readonly HttpStatusCode _status;

        public RoutingHandler(string kpiMetaJson, string dataJson = "{}",
            HttpStatusCode status = HttpStatusCode.OK)
        {
            _kpiMetaJson = kpiMetaJson;
            _dataJson = dataJson;
            _status = status;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri?.AbsolutePath ?? "";

            // /v3/kpi/{id}  -> metadata;  /v3/data/kpi/{id}/municipality/2321 -> data
            var body = url.Contains("/data/") ? _dataJson : _kpiMetaJson;

            return Task.FromResult(new HttpResponseMessage(_status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
