using Microsoft.EntityFrameworkCore;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Results;
using Switchboard;

namespace StoaApp.Application.Features.Reservations.Queries.ListMyReservations;

public sealed record ListMyReservationsQuery : IRequest<Result<IReadOnlyList<ReservationDto>>>;

public sealed class ListMyReservationsQueryHandler(IAppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<ListMyReservationsQuery, Result<IReadOnlyList<ReservationDto>>>
{
    public async Task<Result<IReadOnlyList<ReservationDto>>> Handle(ListMyReservationsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId) return Error.Unauthorized("auth.signed_out", "Sign in first.");

        var mine = await db.Slots.AsNoTracking()
            .SelectMany(s => s.Reservations, (s, r) => new { Slot = s, Reservation = r })
            .Where(x => x.Reservation.CustomerId == userId)
            .OrderBy(x => x.Slot.When.Start)
            .Select(x => new ReservationDto(x.Reservation.Id, x.Slot.Id, x.Slot.Title, x.Slot.When.Start, x.Reservation.Guests, x.Reservation.Status))
            .ToListAsync(cancellationToken);
        return Result<IReadOnlyList<ReservationDto>>.Success(mine);
    }
}
