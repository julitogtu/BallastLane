using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Contracts.Tasks;
using BallastLane.Api.Tests.TestSupport;

namespace BallastLane.Api.Tests.Tasks;

public class ListMyTasksEndpointTests : IAsyncLifetime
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
        _ownerClient = await CreateAuthenticatedClientAsync("listowner@example.com");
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

    private static async Task CreateTaskAsync(
        HttpClient client,
        string title,
        string? status = null,
        string? dueDate = null)
    {
        await client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest(title, null, status, dueDate),
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task List_ReturnsEmptyItems_WhenUserHasNoTasks()
    {
        var response = await _ownerClient.GetAsync("/api/tasks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Empty(body!.Items);
        Assert.Equal(0, body.TotalCount);
        Assert.Equal(1, body.Page);
        Assert.Equal(20, body.PageSize);
    }

    [Fact]
    public async Task List_ReturnsOnlyOwnedTasks_NotAnotherUsersTasks()
    {
        await CreateTaskAsync(_ownerClient, "Owner task");
        using var otherClient = await CreateAuthenticatedClientAsync("listintruder@example.com");
        await CreateTaskAsync(otherClient, "Intruder task");

        var response = await _ownerClient.GetAsync("/api/tasks", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        Assert.Single(body!.Items);
        Assert.Equal("Owner task", body.Items[0].Title);
    }

    [Fact]
    public async Task List_FiltersByStatus()
    {
        await CreateTaskAsync(_ownerClient, "Pending task");
        await CreateTaskAsync(_ownerClient, "Done task", status: "completed");

        var response = await _ownerClient.GetAsync("/api/tasks?status=completed", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        Assert.Single(body!.Items);
        Assert.Equal("Done task", body.Items[0].Title);
    }

    [Fact]
    public async Task List_AppliesDefaultPaging_WhenNotSpecified()
    {
        for (var i = 0; i < 3; i++)
            await CreateTaskAsync(_ownerClient, $"Task {i}");

        var response = await _ownerClient.GetAsync("/api/tasks", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        Assert.Equal(3, body!.Items.Count);
        Assert.Equal(1, body.Page);
        Assert.Equal(20, body.PageSize);
        Assert.Equal(3, body.TotalCount);
    }

    [Fact]
    public async Task List_AppliesExplicitPaging()
    {
        for (var i = 0; i < 5; i++)
            await CreateTaskAsync(_ownerClient, $"Task {i}");

        var page1 = await _ownerClient.GetAsync("/api/tasks?page=1&pageSize=2", TestContext.Current.CancellationToken);
        var page1Body = await page1.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        var page3 = await _ownerClient.GetAsync("/api/tasks?page=3&pageSize=2", TestContext.Current.CancellationToken);
        var page3Body = await page3.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        var pageBeyond = await _ownerClient.GetAsync("/api/tasks?page=10&pageSize=2", TestContext.Current.CancellationToken);
        var pageBeyondBody = await pageBeyond.Content.ReadFromJsonAsync<TaskListResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        Assert.Equal(2, page1Body!.Items.Count);
        Assert.Single(page3Body!.Items);
        Assert.Empty(pageBeyondBody!.Items);
        Assert.Equal(HttpStatusCode.OK, pageBeyond.StatusCode);
        Assert.Equal(5, pageBeyondBody.TotalCount);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task List_ReturnsBadRequest_ForInvalidPagination(string query)
    {
        var response = await _ownerClient.GetAsync($"/api/tasks?{query}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsBadRequest_ForNonNumericPage()
    {
        var response = await _ownerClient.GetAsync("/api/tasks?page=abc", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsBadRequest_ForUnsupportedStatus()
    {
        var response = await _ownerClient.GetAsync("/api/tasks?status=bogus", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsBadRequest_ForDueBeforeWithoutOffset()
    {
        var response = await _ownerClient.GetAsync("/api/tasks?dueBefore=2026-12-25T00:00:00", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsUnauthorized_WhenNoTokenProvided()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.GetAsync("/api/tasks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_ResponseContainsExpectedTopLevelFields()
    {
        await CreateTaskAsync(_ownerClient, "Task");

        var response = await _ownerClient.GetAsync("/api/tasks", TestContext.Current.CancellationToken);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var propertyNames = json.EnumerateObject().Select(p => p.Name).ToArray();

        Assert.Equal(new[] { "items", "page", "pageSize", "totalCount" }, propertyNames, StringComparer.Ordinal);

        var item = json.GetProperty("items")[0];
        var itemPropertyNames = item.EnumerateObject().Select(p => p.Name).ToArray();
        Assert.Equal(
            new[] { "id", "title", "status", "dueDate", "createdAt", "updatedAt" },
            itemPropertyNames,
            StringComparer.Ordinal);
    }
}
