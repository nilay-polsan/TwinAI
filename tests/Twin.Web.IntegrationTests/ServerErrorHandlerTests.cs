using System.Net;
using Xunit.Sdk;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0043: the test client (ApiClient) that gets a 500 stops the test with the reason, instead of a bare "Expected: OK, Actual: InternalServerError".</summary>
public sealed class ServerErrorHandlerTests
{
    private sealed class Answer(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }

    private static ApiClient ClientFor(HttpStatusCode status, string body, params string[] serverExceptions) =>
        new(new HttpClient(new Answer(status, body)) { BaseAddress = new Uri("http://localhost/") }, () => serverExceptions);

    // CB-1
    [Fact]
    public async Task A_500_Stops_The_Test_With_The_Request_The_Body_And_The_Servers_Exception()
    {
        var client = ClientFor(HttpStatusCode.InternalServerError, "boom-in-the-body", "Twin.Web|Error|System.TimeoutException: connect timed out");

        var failure = await Assert.ThrowsAsync<XunitException>(() => client.GetAsync("/api/scenarios"));

        Assert.Contains("GET", failure.Message);
        Assert.Contains("/api/scenarios", failure.Message);
        Assert.Contains("boom-in-the-body", failure.Message);
        Assert.Contains("System.TimeoutException: connect timed out", failure.Message);
        Assert.Matches(@"after \d+ ms", failure.Message);
    }

    // CB-1: nothing but a 500 is touched
    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Any_Other_Answer_Reaches_The_Test_Untouched(HttpStatusCode status)
    {
        var client = ClientFor(status, "the-body");

        var response = await client.GetAsync("/api/scenarios");

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("the-body", await response.Content.ReadAsStringAsync());
    }
}
