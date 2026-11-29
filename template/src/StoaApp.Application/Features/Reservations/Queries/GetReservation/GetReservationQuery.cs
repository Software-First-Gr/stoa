using Microsoft.EntityFrameworkCore;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Results;
using StoaApp.Domain.Aggregates.SlotAggregate;
using Switchboard;

namespace StoaApp.Application.Features.Reservations.Queries.GetReservation;

public sealed record GetReservationQuery(Guid Id) : IRequest<Result<ReservationDto>>;

/// <summary>
/// Staff see any reservation; customers see their own. Anyone else's is "not found", the same answer as an id that
/// does not exist, so ids cannot be probed.
/// </summary>
public sealed class GetReservationQueryHandler(IAppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetReservationQuery, Result<ReservationDto>>
{
    public async Task<Result<ReservationDto>> Handle(GetReservationQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var staff = currentUser.IsStaff;

        // A hand-written projection: the shape crosses the slot and its reservation, where a mapper would hide the join.
        var reservation = await db.Slots.AsNoTracking()
            .SelectMany(s => s.Reservations, (s, r) => new { Slot = s, Reservation = r })
            .Where(x => x.Reservation.Id == request.Id && (staff || x.Reservation.CustomerId == userId))
            .Select(x => new ReservationDto(x.Reservation.Id, x.Slot.Id, x.Slot.Title, x.Slot.When.Start, x.Reservation.Guests, x.Reservation.Status))
            .FirstOrDefaultAsync(cancellationToken);

        return reservation is null ? Result<ReservationDto>.Failure(SlotErrors.ReservationNotFound) : reservation;
    }
}
