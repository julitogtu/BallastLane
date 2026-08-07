using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Contracts.Tasks;
using BallastLane.Api.Tests.TestSupport;
using BallastLane.Domain.Tasks;

namespace BallastLane.Api.Tests.Tasks;

public class GetTaskByIdEndpointTests : IAsyncLifetime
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
        _ownerClient = await CreateAuthenticatedClientAsync("owner@example.com");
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

    private async Task<TaskResponse> CreateTaskAsync(HttpClient client, string title = "Buy milk")
    {
        var response = await client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest(title, "2%", "inProgress", null),
            TestContext.Current.CancellationToken);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken))!;
    }

    [Fact]
    public async Task GetById_ReturnsOk_ForOwnedTask()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(created.Id, body!.Id);
        Assert.Equal("Buy milk", body.Title);
        Assert.Equal("2%", body.Description);
        Assert.Equal(TaskItemStatus.InProgress, body.Status);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_ForUnknownTaskId()
    {
        var response = await _ownerClient.GetAsync($"/api/tasks/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_ForAnotherUsersTask()
    {
        var created = await CreateTaskAsync(_ownerClient);
        using var otherClient = await CreateAuthenticatedClientAsync("intruder@example.com");

        var response = await otherClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ReturnsIdenticalResponse_ForUnknownAndNonOwnedTask()
    {
        var created = await CreateTaskAsync(_ownerClient);
        using var otherClient = await CreateAuthenticatedClientAsync("intruder2@example.com");

        var unknownResponse = await otherClient.GetAsync($"/api/tasks/{Guid.NewGuid()}", TestContext.Current.CancellationToken);
        var nonOwnedResponse = await otherClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);

        var unknownBody = await unknownResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var nonOwnedBody = await nonOwnedResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(unknownResponse.StatusCode, nonOwnedResponse.StatusCode);
        ProblemDetailsAssert.AssertEquivalentIgnoringTraceId(unknownBody, nonOwnedBody);
    }

    [Fact]
    public async Task GetById_ReturnsBadRequest_ForMalformedIdentifier()
    {
        var response = await _ownerClient.GetAsync("/api/tasks/not-a-guid", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ReturnsUnauthorized_WhenNoTokenProvided()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync($"/api/tasks/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetById_ResponseContainsExactlyDocumentedFields()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var propertyNames = json.EnumerateObject().Select(p => p.Name).ToArray();

        Assert.Equal(
            new[] { "id", "title", "description", "status", "dueDate", "createdAt", "updatedAt" },
            propertyNames,
            StringComparer.Ordinal);
    }
}
