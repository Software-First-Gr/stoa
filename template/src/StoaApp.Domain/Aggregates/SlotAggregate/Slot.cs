using StoaApp.Domain.Common;
using StoaApp.Domain.ValueObjects;

namespace StoaApp.Domain.Aggregates.SlotAggregate;

/// <summary>
/// A bookable time at the venue, with a fixed number of seats. The slot owns its reservations, because the rules
/// that matter (capacity, one booking per customer) are about all reservations of a slot at once.
/// The state lives here; the rules live in <c>Slot.Logic.cs</c>.
/// </summary>
public sealed partial class Slot : AuditableEntity<Guid>, IAggregateRoot
{
    private readonly List<Reservation> _reservations = [];

    private Slot() { } // EF

    public string Title { get; private set; } = "";

    public TimeRange When { get; private set; } = null!;

    public int Capacity { get; private set; }

    /// <summary>
    /// Stored, not computed: every booking and cancellation updates this row, so two bookings racing for the last
    /// seat collide on the row version instead of both succeeding.
    /// </summary>
    public int SeatsTaken { get; private set; }

    public int SeatsLeft => Capacity - SeatsTaken;

    public IReadOnlyCollection<Reservation> Reservations => _reservations;
}
