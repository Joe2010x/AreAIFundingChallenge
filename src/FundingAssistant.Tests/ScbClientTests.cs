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
        const string json = """
        [
          { "orgNumber": "556000-0001", "companyName": "Test Hotel AB", "municipalityCode": "2321", "employees": 8 },
          { "orgNumber": "556000-0002", "companyName": "Elsewhere AB", "municipalityCode": "0180" }
        ]
        """;

        var handler = new StubHandler(HttpStatusCode.OK, json);
        var client = new ScbClient(new HttpClient(handler), "auto", "https://example.test/scb", "");

        var result = await client.GetAreWorkplacesAsync();

        Assert.Equal("scb-live", result.DataSource);
        Assert.Single(result.Workplaces);
        Assert.Equal("Test Hotel AB", result.Workplaces[0].CompanyName);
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
