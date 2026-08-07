using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BallastLane.Api.Tests;

public class PingEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Ping_ReturnsOk()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/ping", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
