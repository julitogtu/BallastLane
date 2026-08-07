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

public class UpdateTaskEndpointTests : IAsyncLifetime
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
        _ownerClient = await CreateAuthenticatedClientAsync("updateowner@example.com");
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

    private static async Task<TaskResponse> CreateTaskAsync(HttpClient client, string? status = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", "2%", status, null),
            TestContext.Current.CancellationToken);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken))!;
    }

    [Fact]
    public async Task Update_ReturnsOk_ForValidUpdate_OnOwnedTask()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", "Wholegrain", "InProgress", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal("Buy bread", body!.Title);
        Assert.Equal("Wholegrain", body.Description);
        Assert.Equal(TaskItemStatus.InProgress, body.Status);
    }

    [Fact]
    public async Task Update_ChangesUpdatedAt_ButNotCreatedAt()
    {
        var created = await CreateTaskAsync(_ownerClient);

        await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        var getResponse = await _ownerClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        var body = await getResponse.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        Assert.Equal(created.CreatedAt, body!.CreatedAt);
        Assert.True(body.UpdatedAt >= created.UpdatedAt);
    }

    [Fact]
    public async Task Update_DoesNotChangeOwnership()
    {
        var created = await CreateTaskAsync(_ownerClient);

        await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        // The original owner can still retrieve it; still succeeds after update.
        var getResponse = await _ownerClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_ForUnknownTaskId()
    {
        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{Guid.NewGuid()}",
            new UpdateTaskRequest(null, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_ForAnotherUsersTask()
    {
        var created = await CreateTaskAsync(_ownerClient);
        using var intruderClient = await CreateAuthenticatedClientAsync("updateintruder@example.com");

        var response = await intruderClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Hijacked", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_DoesNotModifyTask_WhenAttemptedByAnotherUser()
    {
        var created = await CreateTaskAsync(_ownerClient);
        using var intruderClient = await CreateAuthenticatedClientAsync("updateintruder2@example.com");

        await intruderClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Hijacked", null, "Pending", null),
            TestContext.Current.CancellationToken);

        var getResponse = await _ownerClient.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        var body = await getResponse.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal("Buy milk", body!.Title);
    }

    [Fact]
    public async Task Update_ReturnsBadRequest_WhenBodyIdConflictsWithRouteId()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(Guid.NewGuid(), "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_Succeeds_WhenBodyIdMatchesRouteId()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(created.Id, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(null, "InProgress")]
    [InlineData("InProgress", "Completed")]
    [InlineData(null, "Completed")]
    [InlineData("Completed", "InProgress")]
    public async Task Update_ReturnsOk_ForAllowedStatusTransitions(string? initialStatus, string newStatus)
    {
        var created = await CreateTaskAsync(_ownerClient, initialStatus);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", null, newStatus, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("InProgress", "Pending")]
    [InlineData("Completed", "Pending")]
    public async Task Update_ReturnsBadRequest_ForDisallowedStatusTransitions(string initialStatus, string newStatus)
    {
        var created = await CreateTaskAsync(_ownerClient, initialStatus);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", null, newStatus, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_ReturnsBadRequest_ForEmptyOrWhitespaceTitle(string title)
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, title, null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsBadRequest_WhenTitleExceedsMaximumLength()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, new string('a', 201), null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsBadRequest_WhenDescriptionExceedsMaximumLength()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", new string('a', 2001), "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsBadRequest_ForMissingStatus()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", null, "", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsBadRequest_ForUnsupportedStatus()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", null, "bogus", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsBadRequest_ForDueDateWithoutOffset()
    {
        var created = await CreateTaskAsync(_ownerClient);

        var response = await _ownerClient.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Buy bread", null, "Pending", "2026-12-25T00:00:00"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsUnauthorized_WhenNoTokenProvided()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.PutAsJsonAsync(
            $"/api/tasks/{Guid.NewGuid()}",
            new UpdateTaskRequest(null, "Buy bread", null, "Pending", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
