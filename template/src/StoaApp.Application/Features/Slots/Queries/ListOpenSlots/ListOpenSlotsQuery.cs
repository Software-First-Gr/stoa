using Mapster;
using Microsoft.EntityFrameworkCore;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Results;
using Switchboard;

namespace StoaApp.Application.Features.Slots.Queries.ListOpenSlots;

/// <summary>Upcoming slots with seats left. Public: anyone may look before signing in.</summary>
public sealed record ListOpenSlotsQuery : IRequest<Result<IReadOnlyList<SlotDto>>>;

public sealed record SlotDto(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, int SeatsLeft);

public sealed class ListOpenSlotsQueryHandler(IAppDbContext db, TimeProvider clock, TypeAdapterConfig mapping)
    : IRequestHandler<ListOpenSlotsQuery, Result<IReadOnlyList<SlotDto>>>
{
    public async Task<Result<IReadOnlyList<SlotDto>>> Handle(ListOpenSlotsQuery request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var slots = await db.Slots.AsNoTracking()
            .Where(s => s.When.Start > now && s.SeatsTaken < s.Capacity)
            .OrderBy(s => s.When.Start)
            .ProjectToType<SlotDto>(mapping)
            .ToListAsync(cancellationToken);
        return Result<IReadOnlyList<SlotDto>>.Success(slots);
    }
}
