using System.Net;
using System.Text;
using FundingAssistant.Core.Integrations;
using Xunit;

namespace FundingAssistant.Tests;

public class ScbClientTests
{
    [Fact]
    public async Task Csv_mode_answers_from_the_fallback_and_says_so()
    {
        var client = new ScbClient(new HttpClient(), "csv", "", "");

        var result = await client.GetAreWorkplacesAsync();

        Assert.Equal("scb-csv", result.DataSource);
        Assert.NotEmpty(result.Workplaces);
        Assert.All(result.Workplaces, w => Assert.Equal("2321", w.MunicipalityCode));
    }

    [Fact]
    public async Task Live_failure_falls_back_to_csv_and_warns()
    {
        var handler = new StubHandler(HttpStatusCode.ServiceUnavailable);
        var client = new ScbClient(new HttpClient(handler), "auto", "https://example.invalid/scb", "");

        var result = await client.GetAreWorkplacesAsync();

        Assert.Equal("scb-csv", result.DataSource);
        Assert.NotNull(result.Warning);
        Assert.NotEmpty(result.Workplaces);
    }

    [Fact]
    public async Task Live_success_is_reported_as_live()
    {
        // The SCB open data API answers a POST with a { columns, data } envelope. The
        // FDB table gives enterprise counts by SNI and size class.
        const string fdbJson = """
        {
          "columns": [
            { "code": "SNI2007", "text": "näringsgren", "type": "d" },
            { "code": "Storleksklass", "text": "storleksklass", "type": "d" },
            { "code": "Tid", "text": "år", "type": "t" },
            { "code": "000002YB", "text": "Antal", "type": "c" }
          ],
          "data": [
            { "key": ["55", "SGR0", "2025"], "values": ["4296"] },
            { "key": ["A-U", "SGR0", "2025"], "values": ["1018821"] }
          ]
        }
        """;

        var handler = new StubHandler(HttpStatusCode.OK, fdbJson);
        var client = new ScbClient(new HttpClient(handler), "auto", "https://example.test/scb", "");

        var result = await client.GetAreWorkplacesAsync();

        // The live API answered, so the source is Live — and it says so.
        Assert.Equal("scb-live", result.DataSource);
        Assert.NotNull(result.LiveStats);
        Assert.Contains(result.LiveStats!, s => s.SniCode == "55" && s.Count == 4296);
        // Individual workplace rows still come from the CSV, and the warning says so.
        Assert.NotEmpty(result.Workplaces);
        Assert.NotNull(result.Warning);
        Assert.Contains("CSV", result.Warning, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Fdb_response_is_parsed_into_enterprise_stats()
    {
        const string fdbJson = """
        {
          "columns": [],
          "data": [
            { "key": ["79", "SGR2", "2025"], "values": ["479"] }
          ]
        }
        """;

        var stats = ScbClient.ParseFdbResponse(fdbJson);

        Assert.Single(stats);
        Assert.Equal("79", stats[0].SniCode);
        Assert.Equal("SGR2", stats[0].SizeClass);
        Assert.Equal(2025, stats[0].Year);
        Assert.Equal(479, stats[0].Count);
    }

    [Fact]
    public async Task Bas_employment_is_read_for_are_2321()
    {
        const string basJson = """
        {
          "columns": [],
          "data": [
            { "key": ["2321", "2025M01"], "values": ["7100"] },
            { "key": ["2321", "2025M12"], "values": ["7108"] }
          ]
        }
        """;

        var handler = new StubHandler(HttpStatusCode.OK, basJson);
        var client = new ScbClient(new HttpClient(handler), "auto", "", "");

        var stat = await client.GetAreEmploymentAsync();

        Assert.NotNull(stat);
        Assert.Equal("2321", stat!.MunicipalityCode);
        Assert.Equal("2025M12", stat.Period);
        Assert.Equal(7108, stat.Value);
    }

    [Fact]
    public void Workplaces_outside_2321_are_filtered_out()
    {
        const string json = """
        [
          { "orgNumber": "556000-0003", "companyName": "Stockholm AB", "municipalityCode": "0180" }
        ]
        """;

        var parsed = ScbClient.ParseScbJson(json);

        Assert.Empty(parsed);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public StubHandler(HttpStatusCode status, string body = "")
        {
            _status = status;
            _body = body;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            };

            return Task.FromResult(response);
        }
    }
}
