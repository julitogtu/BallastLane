using BallastLane.Application.Common.Interfaces;
using BallastLane.Domain.Tasks;
using BallastLane.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
