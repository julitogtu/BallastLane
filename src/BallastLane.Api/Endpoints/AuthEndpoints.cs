using BallastLane.Api.Contracts.Auth;
using BallastLane.Api.Extensions;
using BallastLane.Application.Users.Login;
using BallastLane.Application.Users.Register;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BallastLane.Api.Endpoints;

public sealed class AuthEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", Register)
            .WithName("RegisterUser")
            .WithSummary("Register a new user")
            .Produces<RegisterResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", Login)
            .WithName("LoginUser")
            .WithSummary("Authenticate and receive a bearer token")
            .Produces<LoginResponse>()
            .Produces(StatusCodes.Status401Unauthorized);
    }

    private static async Task<Results<Created<RegisterResponse>, ProblemHttpResult>> Register(
        RegisterRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new RegisterUserCommand(request.Email, request.Password), ct);

        if (!result.IsSuccess)
        {
            return TypedResults.Problem(
                detail: result.Errors[0],
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflict");
        }

        var response = new RegisterResponse(result.Value!.Id, result.Value.Email);
        return TypedResults.Created($"/api/auth/{response.Id}", response);
    }

    private static async Task<Results<Ok<LoginResponse>, UnauthorizedHttpResult>> Login(
        LoginRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new LoginUserCommand(request.Email, request.Password), ct);

        return result.IsSuccess
            ? TypedResults.Ok(new LoginResponse(result.Value!.AccessToken, result.Value.ExpiresAtUtc))
            : TypedResults.Unauthorized();
    }
}
