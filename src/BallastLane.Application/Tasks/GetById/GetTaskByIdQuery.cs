using BallastLane.Domain.Common;
using Mediator;

namespace BallastLane.Application.Tasks.GetById;

public sealed record GetTaskByIdQuery(Guid UserId, Guid TaskId) : IQuery<Result<GetTaskByIdResult>>;
