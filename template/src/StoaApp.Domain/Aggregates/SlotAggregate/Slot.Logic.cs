using StoaApp.Common.Enums;
using StoaApp.Common.Results;
using StoaApp.Domain.ValueObjects;

namespace StoaApp.Domain.Aggregates.SlotAggregate;

public sealed partial class Slot
{
    public const int MaxCapacity = 500;
    public const int MaxPartySize = 8;

    /// <summary>Customers may cancel up to this long before the start. Staff may cancel until the start.</summary>
    public static readonly TimeSpan CustomerCancellationCutoff = TimeSpan.FromHours(24);

    public static Result<Slot> Create(Guid id, string title, TimeRange when, int capacity, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(title)) return SlotErrors.TitleRequired;
        if (capacity is < 1 or > MaxCapacity) return SlotErrors.CapacityOutOfRange;
        if (when.Start <= now) return SlotErrors.StartsInThePast;

        return new Slot { Id = id, Title = title.Trim(), When = when, Capacity = capacity };
    }

    public bool HasStarted(DateTimeOffset now) => now >= When.Start;

    public Result<Reservation> Book(Guid reservationId, string customerId, int guests, DateTimeOffset now)
    {
        if (HasStarted(now)) return SlotErrors.AlreadyStarted;
        if (guests is < 1 or > MaxPartySize) return SlotErrors.PartySizeOutOfRange;
        if (_reservations.Any(r => r.CustomerId == customerId && r.Status == EnReservationStatus.Confirmed))
            return SlotErrors.AlreadyBooked;
        if (guests > SeatsLeft) return SlotErrors.NotEnoughSeats(SeatsLeft);

        var reservation = new Reservation(reservationId, Id, customerId, guests);
        _reservations.Add(reservation);
        SeatsTaken += guests;
        return reservation;
    }

    /// <summary>
    /// Cancels a reservation. Someone else's reservation answers "not found", not "forbidden":
    /// "forbidden" would confirm to a stranger that the reservation exists.
    /// </summary>
    public Result Cancel(Guid reservationId, string byUserId, bool byStaff, DateTimeOffset now)
    {
        var reservation = _reservations.FirstOrDefault(r => r.Id == reservationId);
        if (reservation is null || (!byStaff && reservation.CustomerId != byUserId)) return SlotErrors.ReservationNotFound;
        if (reservation.Status == EnReservationStatus.Cancelled) return SlotErrors.AlreadyCancelled;
        if (HasStarted(now)) return SlotErrors.AlreadyStarted;
        if (!byStaff && When.Start - now < CustomerCancellationCutoff) return SlotErrors.TooLateToCancel;

        reservation.MarkCancelled();
        SeatsTaken -= reservation.Guests;
        return Result.Success();
    }
}
