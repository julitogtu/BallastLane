using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Tests.TestSupport;

namespace BallastLane.Api.Tests.Quality;

public class ErrorResponseShapeTests : IAsyncLifetime
{
    private readonly AuthApiFactory _factory = new();
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
        _client = _factory.CreateClient();
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        return ValueTask.CompletedTask;
    }

    private static void AssertIsProblemDetailsShaped(JsonElement json, int expectedStatus)
    {
        Assert.True(json.TryGetProperty("title", out _), "Expected a 'title' property in the ProblemDetails body.");
        Assert.True(json.TryGetProperty("status", out var status), "Expected a 'status' property in the ProblemDetails body.");
        Assert.Equal(expectedStatus, status.GetInt32());
    }

    [Fact]
    public async Task NotFound_ForAuthenticatedRequest_ReturnsProblemDetailsShapedBody()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("errorshape@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("errorshape@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);

        var response = await _client.GetAsync($"/api/tasks/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        AssertIsProblemDetailsShaped(json, 404);
    }

    [Fact]
    public async Task Unauthorized_ForMissingToken_ReturnsProblemDetailsShapedBody()
    {
        var response = await _client.GetAsync("/api/tasks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        AssertIsProblemDetailsShaped(json, 401);
    }

    [Fact]
    public async Task Unauthorized_ForMalformedToken_Returns401_WithProblemDetailsShapedBody()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "this-is-not-a-valid-jwt");

        var response = await _client.GetAsync("/api/tasks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        AssertIsProblemDetailsShaped(json, 401);
    }
}
