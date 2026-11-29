using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using StoaApp.Application.Abstractions;
using StoaApp.Domain.Common;

namespace StoaApp.Infrastructure.Persistence;

/// <summary>
/// Stamps who and when on every save. Doing it here, once, means no handler has to remember it.
/// </summary>
public sealed class AuditingInterceptor(ICurrentUser currentUser, TimeProvider clock) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context) Stamp(context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is { } context) Stamp(context);
        return base.SavingChanges(eventData, result);
    }

    private void Stamp(DbContext context)
    {
        var now = clock.GetUtcNow();
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is not AuditableEntity<Guid> entity) continue;
            if (entry.State == EntityState.Added) entity.MarkCreated(now, currentUser.UserId);
            else if (entry.State == EntityState.Modified) entity.MarkUpdated(now, currentUser.UserId);
        }
    }
}
