using System.Net;
using System.Net.Http.Json;
using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Tests.TestSupport;

namespace BallastLane.Api.Tests.Auth;

public class AuthEndpointsTests : IAsyncLifetime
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

    [Fact]
    public async Task Register_ReturnsCreated_ForValidInput()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("newuser@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<RegisterResponse>(TestContext.Current.CancellationToken);
        Assert.Equal("newuser@example.com", body!.Email);
        Assert.NotEqual(Guid.Empty, body.Id);
    }

    [Fact]
    public async Task Register_ReturnsConflict_ForDuplicateNormalizedEmail()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("duplicate@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("  Duplicate@Example.com  ", "Password2"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("", "Password1")]
    [InlineData("not-an-email", "Password1")]
    [InlineData("valid@example.com", "short1")]
    [InlineData("valid@example.com", "")]
    public async Task Register_ReturnsBadRequest_ForInvalidInput(string email, string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, password),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsOk_ForValidCredentials()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("login@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("login@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.True(body.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_ForUnknownEmail()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("nobody@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_ForWrongPassword()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("wrongpass@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("wrongpass@example.com", "WrongPassword"),
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsIdenticalResponseBody_ForUnknownEmailAndWrongPassword()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("identical@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        var unknownEmailResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("nobody-else@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        var wrongPasswordResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("identical@example.com", "WrongPassword"),
            TestContext.Current.CancellationToken);

        var unknownEmailBody = await unknownEmailResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var wrongPasswordBody = await wrongPasswordResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(unknownEmailResponse.StatusCode, wrongPasswordResponse.StatusCode);
        ProblemDetailsAssert.AssertEquivalentIgnoringTraceId(unknownEmailBody, wrongPasswordBody);
    }

    [Fact]
    public async Task Tasks_ReturnsUnauthorized_WhenNoTokenProvided()
    {
        var response = await _client.GetAsync("/api/tasks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Tasks_ReturnsSuccess_WhenAuthenticated()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("taskuser@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("taskuser@example.com", "Password1"),
            TestContext.Current.CancellationToken);
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(TestContext.Current.CancellationToken);

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", login!.AccessToken);

        var response = await _client.GetAsync("/api/tasks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
