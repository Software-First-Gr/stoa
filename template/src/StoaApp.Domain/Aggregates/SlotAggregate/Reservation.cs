using StoaApp.Common.Enums;
using StoaApp.Domain.Common;

namespace StoaApp.Domain.Aggregates.SlotAggregate;

/// <summary>
/// One customer's seats in a slot. Created and cancelled through <see cref="Slot"/> only, so the slot's seat count
/// can never disagree with its reservations.
/// </summary>
public sealed class Reservation : AuditableEntity<Guid>
{
    private Reservation() { } // EF

    internal Reservation(Guid id, Guid slotId, string customerId, int guests)
    {
        Id = id;
        SlotId = slotId;
        CustomerId = customerId;
        Guests = guests;
        Status = EnReservationStatus.Confirmed;
    }

    public Guid SlotId { get; private set; }

    public string CustomerId { get; private set; } = "";

    public int Guests { get; private set; }

    public EnReservationStatus Status { get; private set; }

    internal void MarkCancelled() => Status = EnReservationStatus.Cancelled;
}
