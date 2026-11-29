using Mapster;
#if (sample)
using StoaApp.Application.Features.Slots.Queries.ListOpenSlots;
using StoaApp.Domain.Aggregates.SlotAggregate;
#endif

namespace StoaApp.Application.Mapping;

/// <summary>
/// Every mapping in one config, compiled at startup: a mapping that cannot work fails the app on boot
/// (and in the unit tests), not on the first request that needs it.
/// Use Mapster for straight shapes; write the Select by hand when a shape joins aggregates.
/// </summary>
public static class MappingConfig
{
    public static TypeAdapterConfig Create()
    {
        var config = new TypeAdapterConfig { RequireExplicitMapping = true, RequireDestinationMemberSource = true };
#if (sample)

        config.NewConfig<Slot, SlotDto>()
            .Map(d => d.StartsAt, s => s.When.Start)
            .Map(d => d.EndsAt, s => s.When.End)
            .Map(d => d.SeatsLeft, s => s.Capacity - s.SeatsTaken);
#endif

        config.Compile();
        return config;
    }
}
