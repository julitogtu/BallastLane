using BallastLane.Domain.Tasks;
using BallastLane.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Application.Common.Interfaces;

public interface IAppDbContext
{
    DbSet<User> Users { get; }

    DbSet<TaskItem> Tasks { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
