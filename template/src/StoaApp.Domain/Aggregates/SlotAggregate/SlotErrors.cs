using StoaApp.Common.Results;

namespace StoaApp.Domain.Aggregates.SlotAggregate;

/// <summary>Every way a slot can say no, in one place, so the codes stay stable for API clients.</summary>
public static class SlotErrors
{
    public static readonly Error TitleRequired = Error.Validation("slot.title_required", "A slot needs a title.");
    public static readonly Error CapacityOutOfRange = Error.Validation("slot.capacity_out_of_range", $"Capacity must be between 1 and {Slot.MaxCapacity}.");
    public static readonly Error StartsInThePast = Error.Validation("slot.starts_in_the_past", "A slot must start in the future.");
    public static readonly Error PartySizeOutOfRange = Error.Validation("slot.party_size_out_of_range", $"A reservation is for 1 to {Slot.MaxPartySize} guests.");
    public static readonly Error AlreadyStarted = Error.Conflict("slot.already_started", "This slot has already started.");
    public static readonly Error AlreadyBooked = Error.Conflict("slot.already_booked", "You already have a reservation in this slot.");
    public static readonly Error AlreadyCancelled = Error.Conflict("reservation.already_cancelled", "This reservation is already cancelled.");
    public static readonly Error TooLateToCancel = Error.Conflict("reservation.too_late_to_cancel", $"Reservations can be cancelled up to {Slot.CustomerCancellationCutoff.TotalHours:0} hours before the start.");
    public static readonly Error SlotNotFound = Error.NotFound("slot.not_found", "No such slot.");
    public static readonly Error ReservationNotFound = Error.NotFound("reservation.not_found", "No such reservation.");
    public static readonly Error ChangedMeanwhile = Error.Conflict("slot.changed_meanwhile", "Someone else changed this slot at the same time. Try again.");

    public static Error NotEnoughSeats(int left) => Error.Conflict("slot.not_enough_seats", left == 0 ? "This slot is full." : $"Only {left} seats left.");
}
