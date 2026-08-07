using BallastLane.Domain.Common;
using Mediator;

namespace BallastLane.Application.Tasks.Delete;

public sealed record DeleteTaskCommand(Guid UserId, Guid TaskId) : ICommand<Result>;
