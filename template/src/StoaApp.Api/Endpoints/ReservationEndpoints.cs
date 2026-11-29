using StoaApp.Api.Http;
using StoaApp.Application.Features.Reservations.Commands.CancelReservation;
using StoaApp.Application.Features.Reservations.Queries.GetReservation;
using StoaApp.Application.Features.Reservations.Queries.ListMyReservations;
using Switchboard;

namespace StoaApp.Api.Endpoints;

internal static class ReservationEndpoints
{
    public static IEndpointRouteBuilder MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/api/reservations").WithTags("Reservations");

        reservations.MapGet("/mine", async (ISender sender, CancellationToken ct) => (await sender.Send(new ListMyReservationsQuery(), ct)).ToHttp())
            .RequireAuthorization(Policies.Customer);

        // Signed in is enough here: the query itself decides "yours, or staff". The access matrix checks both halves.
        reservations.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) => (await sender.Send(new GetReservationQuery(id), ct)).ToHttp())
            .RequireAuthorization();

        reservations.MapPost("/{id:guid}/cancel", async (Guid id, ISender sender, CancellationToken ct) => (await sender.Send(new CancelReservationCommand(id), ct)).ToHttp())
            .RequireAuthorization();

        return app;
    }
}
