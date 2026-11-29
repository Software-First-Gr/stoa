using StoaApp.Api.Http;
using StoaApp.Application.Features.Reservations.Commands.BookReservation;
using StoaApp.Application.Features.Slots.Commands.CreateSlot;
using StoaApp.Application.Features.Slots.Queries.ListOpenSlots;
using Switchboard;

namespace StoaApp.Api.Endpoints;

internal static class SlotEndpoints
{
    public static IEndpointRouteBuilder MapSlotEndpoints(this IEndpointRouteBuilder app)
    {
        var slots = app.MapGroup("/api/slots").WithTags("Slots");

        slots.MapGet("/", async (ISender sender, CancellationToken ct) => (await sender.Send(new ListOpenSlotsQuery(), ct)).ToHttp())
            .AllowAnonymous();

        slots.MapPost("/", async (CreateSlotCommand command, ISender sender, CancellationToken ct) =>
                (await sender.Send(command, ct)).ToCreated(id => $"/api/slots/{id}"))
            .RequireAuthorization(Policies.Staff);

        slots.MapPost("/{slotId:guid}/reservations", async (Guid slotId, BookReservationBody body, ISender sender, CancellationToken ct) =>
                (await sender.Send(new BookReservationCommand(slotId, body.Guests), ct)).ToCreated(id => $"/api/reservations/{id}"))
            .RequireAuthorization(Policies.Customer);

        return app;
    }

    internal sealed record BookReservationBody(int Guests);
}
