using System.Net.Http.Headers;
using System.Net.Http.Json;
using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Contracts.Tasks;
using BallastLane.Api.Tests.TestSupport;

namespace BallastLane.Api.Tests.Quality;

public class LoggingRedactionTests : IAsyncLifetime
{
    private const string Password = "Password1SuperSecret";

    private readonly LogCapturingApiFactory _factory = new();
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

    [Fact]
    public async Task Logs_NeverContain_PlaintextPassword_OrBearerToken()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("logredaction@example.com", Password),
            TestContext.Current.CancellationToken);

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("logredaction@example.com", Password),
            TestContext.Current.CancellationToken);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);
        var accessToken = login!.AccessToken;

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", null, null, null),
            TestContext.Current.CancellationToken);
        await _client.GetAsync("/api/tasks", TestContext.Current.CancellationToken);

        var messages = _factory.LoggerProvider.Messages;

        Assert.Contains(messages, m => m.StartsWith("Microsoft.AspNetCore.HttpLogging", StringComparison.Ordinal));
        Assert.DoesNotContain(messages, m => m.Contains(Password, StringComparison.Ordinal));
        Assert.DoesNotContain(messages, m => m.Contains(accessToken, StringComparison.Ordinal));
    }
}
