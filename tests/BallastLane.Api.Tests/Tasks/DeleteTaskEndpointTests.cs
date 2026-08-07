using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Contracts.Tasks;
using BallastLane.Api.Tests.TestSupport;

namespace BallastLane.Api.Tests.Tasks;

public class DeleteTaskEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly AuthApiFactory _factory = new();
    private HttpClient _ownerClient = null!;

    public async ValueTask InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
        _ownerClient = await CreateAuthenticatedClientAsync("deleteowner@example.com");
    }

    public ValueTask DisposeAsync()
    {
        _ownerClient.Dispose();
        _factory.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email)
    {
        var client = _factory.CreateClient();

        await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Password1"),
            TestContext.Current.CancellationToken);
        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "Password1"),
            TestContext.Current.CancellationToken);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return client;
    }

    private static async Task<TaskResponse> CreateTaskAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", null, null, null),
            TestContext.Current.CancellationToken);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken))!;
    }

    [Fact]
    public async Task Delete_ReturnsNoContent_ForOwnedTask()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ReturnsEmptyBody()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Empty(body);
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_ForUnknownTaskId()
    {
        var response = await _ownerClient.DeleteAsync($"/api/tasks/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_ForAnotherUsersTask()
    {
        var created = await CreateTaskAsync(_ownerClient);
        using var intruderClient = await CreateAuthenticatedClientAsync("deleteintruder@example.com");

        var response = await intruderClient.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_DoesNotDeleteTask_WhenAttemptedByAnotherUser()
    {
        var created = await CreateTaskAsync(_ownerClient);
        using var intruderClient = await CreateAuthenticatedClientAsync("deleteintruder2@example.com");

        await intruderClient.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);

        var getResponse = await _ownerClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_OnRepeatedDelete()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var first = await _ownerClient.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        var second = await _ownerClient.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    [Fact]
    public async Task Delete_ReturnsUnauthorized_WhenNoTokenProvided()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.DeleteAsync($"/api/tasks/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Delete_CausesSubsequentGetById_ToReturnNotFound()
    {
        var created = await CreateTaskAsync(_ownerClient);

        await _ownerClient.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        var getResponse = await _ownerClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_CausesSubsequentList_ToExcludeTheTask()
    {
        var created = await CreateTaskAsync(_ownerClient);
        await CreateTaskAsync(_ownerClient);

        await _ownerClient.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        var listResponse = await _ownerClient.GetAsync("/api/tasks", TestContext.Current.CancellationToken);
        var body = await listResponse.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        Assert.DoesNotContain(body!.Items, i => i.Id == created.Id);
        Assert.Equal(1, body.TotalCount);
    }
}
