using Microsoft.EntityFrameworkCore;
#if (sample)
using StoaApp.Domain.Aggregates.SlotAggregate;
#endif
using StoaApp.Domain.Aggregates.UserAggregate;

namespace StoaApp.Application.Abstractions;

/// <summary>
/// The database, as the use cases see it: one set per aggregate root, never per child entity.
/// EF Core already is a unit of work and a repository, so there is no extra layer on top.
/// </summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
#if (sample)

    DbSet<Slot> Slots { get; }
#endif

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
