using Microsoft.EntityFrameworkCore;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Enums;
#if (sample)
using StoaApp.Domain.Aggregates.SlotAggregate;
using StoaApp.Domain.ValueObjects;
#endif
using StoaApp.Domain.Aggregates.UserAggregate;

namespace StoaApp.Infrastructure.Persistence;

/// <summary>
/// Users and records for local runs and tests. Fixed ids, so tests can say "ana's reservation" instead of
/// searching for it. Never runs in Production.
/// </summary>
public static class DemoData
{
    /// <summary>Public on purpose: these accounts exist only in Development and Testing.</summary>
    public const string Password = "stoa-demo";

    public static readonly Guid Ana = new("00000000-0000-0000-0000-00000000a0a1");
    public static readonly Guid Ben = new("00000000-0000-0000-0000-00000000b0b1");
    public static readonly Guid Sam = new("00000000-0000-0000-0000-00000000c0c1");
#if (sample)

    public static readonly Guid AnasSlot = new("00000000-0000-0000-0000-0000000005a1");
    public static readonly Guid BensSlot = new("00000000-0000-0000-0000-0000000005b1");
    public static readonly Guid AnasReservation = new("00000000-0000-0000-0000-0000000004a1");
    public static readonly Guid BensReservation = new("00000000-0000-0000-0000-0000000004b1");
#endif

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, TimeProvider clock, CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken)) return;

        var hash = hasher.Hash(Password);
        db.Users.AddRange(
            new User(Ana, "ana", hash, EnRole.Customer),
            new User(Ben, "ben", hash, EnRole.Customer),
            new User(Sam, "sam", hash, EnRole.Staff));
#if (sample)

        var now = clock.GetUtcNow();
        var inTwoDays = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddDays(2).AddHours(19);
        db.Slots.Add(SlotWith(AnasSlot, "Friday dinner", inTwoDays, Ana.ToString(), AnasReservation, now));
        db.Slots.Add(SlotWith(BensSlot, "Saturday lunch", inTwoDays.AddDays(1).AddHours(-6), Ben.ToString(), BensReservation, now));
        db.Slots.Add(Slot.Create(Guid.CreateVersion7(), "Sunday brunch", TimeRange.Create(inTwoDays.AddDays(2).AddHours(-8), inTwoDays.AddDays(2).AddHours(-6)).Value, 30, now).Value);
#else
        _ = clock;
#endif
        await db.SaveChangesAsync(cancellationToken);
    }
#if (sample)

    private static Slot SlotWith(Guid id, string title, DateTimeOffset start, string customerId, Guid reservationId, DateTimeOffset now)
    {
        var slot = Slot.Create(id, title, TimeRange.Create(start, start.AddHours(2)).Value, 20, now).Value;
        slot.Book(reservationId, customerId, 2, now);
        return slot;
    }
#endif
}
