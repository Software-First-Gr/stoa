using StoaApp.Common.Enums;

namespace StoaApp.Application.Features.Reservations.Queries;

public sealed record ReservationDto(Guid Id, Guid SlotId, string SlotTitle, DateTimeOffset StartsAt, int Guests, EnReservationStatus Status);
