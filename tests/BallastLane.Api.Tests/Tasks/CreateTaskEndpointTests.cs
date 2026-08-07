using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Contracts.Tasks;
using BallastLane.Api.Tests.TestSupport;
using BallastLane.Domain.Tasks;
using BallastLane.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BallastLane.Api.Tests.Tasks;

public class CreateTaskEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly AuthApiFactory _factory = new();
    private HttpClient _client = null!;
    private Guid _userId;

    public async ValueTask InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
        _client = _factory.CreateClient();

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("taskowner@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        var registered = await registerResponse.Content.ReadFromJsonAsync<RegisterResponse>(TestContext.Current.CancellationToken);
        _userId = registered!.Id;

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("taskowner@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Create_ReturnsCreated_ForMinimumValidInput()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", null, null, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal("Buy milk", body!.Title);
        Assert.Equal(TaskItemStatus.Pending, body.Status);
        Assert.Null(body.Description);
        Assert.Null(body.DueDate);
    }

    [Fact]
    public async Task Create_SetsLocationHeader_ToTaskResourceUri()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", null, null, null),
            TestContext.Current.CancellationToken);

        var body = await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        Assert.Equal($"/api/tasks/{body!.Id}", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Create_PersistsTask_OwnedByAuthenticatedUser_RegardlessOfClientInput()
    {
        var otherUserId = Guid.NewGuid();
        var payload = $$"""{"title":"Buy milk","userId":"{{otherUserId}}"}""";
        using var content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/tasks", content, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.Tasks.SingleAsync(t => t.Id == body!.Id, TestContext.Current.CancellationToken);

        Assert.Equal(_userId, stored.UserId);
        Assert.NotEqual(otherUserId, stored.UserId);
    }

    [Fact]
    public async Task Create_UsesSuppliedStatusAndDescriptionAndDueDate()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", "2%", "inProgress", "2026-12-25T09:00:00-05:00"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<TaskResponse>(ResponseJsonOptions, TestContext.Current.CancellationToken);

        Assert.Equal("2%", body!.Description);
        Assert.Equal(TaskItemStatus.InProgress, body.Status);
        Assert.Equal(DateTime.Parse("2026-12-25T14:00:00Z").ToUniversalTime(), body.DueDate);
    }

    [Fact]
    public async Task Create_ReturnsUnauthorized_WhenNoTokenProvided()
    {
        using var anonymousClient = _factory.CreateClient();

        var response = await anonymousClient.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", null, null, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_ReturnsBadRequest_ForEmptyOrWhitespaceTitle(string title)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest(title, null, null, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_WhenTitleExceedsMaximumLength()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest(new string('a', 201), null, null, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_WhenDescriptionExceedsMaximumLength()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", new string('a', 2001), null, null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_ForUnsupportedStatusValue()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", null, "bogus", null),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_WhenDueDateHasNoOffset()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", null, null, "2026-12-25T00:00:00"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_ForMalformedJsonBody()
    {
        const string payload = """{"title": "Buy milk", """;
        using var content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/tasks", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_ResponseDoesNotExposePersistenceOnlyFields()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskRequest("Buy milk", null, null, null),
            TestContext.Current.CancellationToken);

        var json = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var propertyNames = json.EnumerateObject().Select(p => p.Name).ToArray();

        Assert.Equal(
            new[] { "id", "title", "description", "status", "dueDate", "createdAtUtc", "updatedAtUtc" },
            propertyNames,
            StringComparer.Ordinal);
    }
}
