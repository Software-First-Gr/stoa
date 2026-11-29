using Microsoft.EntityFrameworkCore;
using StoaApp.Application.Abstractions;
#if (sample)
using StoaApp.Domain.Aggregates.SlotAggregate;
#endif
using StoaApp.Domain.Aggregates.UserAggregate;

namespace StoaApp.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
#if (sample)

    public DbSet<Slot> Slots => Set<Slot>();
#endif

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
