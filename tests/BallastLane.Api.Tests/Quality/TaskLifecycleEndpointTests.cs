using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Contracts.Tasks;
using BallastLane.Api.Tests.TestSupport;
using BallastLane.Domain.Tasks;

namespace BallastLane.Api.Tests.Quality;

public class TaskLifecycleEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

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

    [Fact]
    public async Task FullAuthenticatedCrudLifecycle_BehavesCorrectlyEndToEnd()
    {
        // Register.
        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("lifecycle@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        // Login.
        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("lifecycle@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);

        // Create.
        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Write report", "Q3 numbers", null, null),
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(TaskItemStatus.Pending, created!.Status);

        // Retrieve.
        var getResponse = await _client.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(created.Id, fetched!.Id);

        // List.
        var listResponse = await _client.GetAsync("/api/tasks", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Contains(list!.Items, i => i.Id == created.Id);

        // Update (progress the status and edit the title).
        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/tasks/{created.Id}",
            new UpdateTaskRequest(null, "Write final report", "Q3 numbers, revised", "InProgress", null),
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal("Write final report", updated!.Title);
        Assert.Equal(TaskItemStatus.InProgress, updated.Status);
        Assert.Equal(created.CreatedAt, updated.CreatedAt);

        // Retrieve again to confirm the update persisted.
        var getAfterUpdateResponse = await _client.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        var afterUpdate = await getAfterUpdateResponse.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal("Write final report", afterUpdate!.Title);
        Assert.Equal(TaskItemStatus.InProgress, afterUpdate.Status);

        // Delete.
        var deleteResponse = await _client.DeleteAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Not found afterward, both by id and in the list.
        var getAfterDeleteResponse = await _client.GetAsync($"/api/tasks/{created.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, getAfterDeleteResponse.StatusCode);

        var listAfterDeleteResponse = await _client.GetAsync("/api/tasks", TestContext.Current.CancellationToken);
        var listAfterDelete = await listAfterDeleteResponse.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(listAfterDelete!.Items, i => i.Id == created.Id);
    }
}
