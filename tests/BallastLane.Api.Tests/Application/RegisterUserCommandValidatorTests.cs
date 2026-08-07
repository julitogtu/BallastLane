using BallastLane.Application.Users.Register;

namespace BallastLane.Api.Tests.Application;

public class RegisterUserCommandValidatorTests
{
    private readonly RegisterUserCommandValidator _validator = new();

    [Fact]
    public async Task Validate_Succeeds_ForValidCommand()
    {
        var result = await _validator.ValidateAsync(
            new RegisterUserCommand("user@example.com", "Password1"),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    public async Task Validate_Fails_ForInvalidEmail(string email)
    {
        var result = await _validator.ValidateAsync(
            new RegisterUserCommand(email, "Password1"),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Email));
    }

    [Theory]
    [InlineData("")]
    [InlineData("short1")]
    public async Task Validate_Fails_ForWeakPassword(string password)
    {
        var result = await _validator.ValidateAsync(
            new RegisterUserCommand("user@example.com", password),
            TestContext.Current.CancellationToken);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserCommand.Password));
    }
}
