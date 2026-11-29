using System.Net;
using Api.FunctionalTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoaApp.Infrastructure.Persistence;

namespace Api.FunctionalTests.Sample;

/// <summary>The sample's use cases through HTTP: what a client sees, status codes included.</summary>
[Collection(ApiCollection.Name)]
public sealed class ReservationFlowTests(ApiFactory app) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task ListSlots_Anonymous_SeesOpenSlots()
    {
        var slots = await app.CreateClient().GetFromJsonAsync<List<SlotResponse>>("/api/slots", Ct);

        slots!.Count.ShouldBe(3);
        slots.ShouldContain(s => s.Id == DemoData.AnasSlot && s.SeatsLeft == 18);
    }

    [Fact]
    public async Task Book_FreeSlot_ShowsUpInMine()
    {
        var ben = await app.SignedInAs("ben");

        var response = await ben.PostAsJsonAsync($"/api/slots/{DemoData.AnasSlot}/reservations", new { guests = 3 }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var mine = await ben.GetFromJsonAsync<List<ReservationResponse>>("/api/reservations/mine", Ct);
        mine!.ShouldContain(r => r.SlotId == DemoData.AnasSlot && r.Guests == 3 && r.Status == "Confirmed");
    }

    [Fact]
    public async Task Book_SameSlotTwice_IsAConflict()
    {
        var ana = await app.SignedInAs("ana");

        var response = await ana.PostAsJsonAsync($"/api/slots/{DemoData.AnasSlot}/reservations", new { guests = 1 }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("slot.already_booked");
    }

    [Fact]
    public async Task Book_TooManyGuests_IsAValidationProblem()
    {
        var ben = await app.SignedInAs("ben");

        var response = await ben.PostAsJsonAsync($"/api/slots/{DemoData.AnasSlot}/reservations", new { guests = 9 }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("Guests");
    }

    [Fact]
    public async Task Book_UnknownSlot_IsNotFound()
    {
        var ben = await app.SignedInAs("ben");

        var response = await ben.PostAsJsonAsync($"/api/slots/{Guid.NewGuid()}/reservations", new { guests = 1 }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Book_TwoAtOnceForTheLastSeats_OnlyOneWins()
    {
        var sam = await app.SignedInAs("sam");
        var start = DateTimeOffset.UtcNow.AddDays(5);
        var created = await sam.PostAsJsonAsync("/api/slots", new { title = "Tiny table", startsAt = start, endsAt = start.AddHours(1), capacity = 2 }, Ct);
        var slotId = await created.Content.ReadFromJsonAsync<Guid>(Ct);
        var ana = await app.SignedInAs("ana");
        var ben = await app.SignedInAs("ben");

        var responses = await Task.WhenAll(
            ana.PostAsJsonAsync($"/api/slots/{slotId}/reservations", new { guests = 2 }, Ct),
            ben.PostAsJsonAsync($"/api/slots/{slotId}/reservations", new { guests = 2 }, Ct));

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
    }

    [Fact]
    public async Task Cancel_OwnReservation_FreesTheSeats()
    {
        var ana = await app.SignedInAs("ana");

        var response = await ana.PostAsync($"/api/reservations/{DemoData.AnasReservation}/cancel", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var reservation = await ana.GetFromJsonAsync<ReservationResponse>($"/api/reservations/{DemoData.AnasReservation}", Ct);
        reservation!.Status.ShouldBe("Cancelled");
        var slots = await app.CreateClient().GetFromJsonAsync<List<SlotResponse>>("/api/slots", Ct);
        slots!.Single(s => s.Id == DemoData.AnasSlot).SeatsLeft.ShouldBe(20);
    }

    [Fact]
    public async Task CreateSlot_Staff_IsCreatedAndListed()
    {
        var sam = await app.SignedInAs("sam");
        var start = DateTimeOffset.UtcNow.AddDays(10);

        var response = await sam.PostAsJsonAsync("/api/slots", new { title = "Wine night", startsAt = start, endsAt = start.AddHours(3), capacity = 40 }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location!.ToString().ShouldStartWith("/api/slots/");
        var slots = await app.CreateClient().GetFromJsonAsync<List<SlotResponse>>("/api/slots", Ct);
        slots!.ShouldContain(s => s.Title == "Wine night" && s.SeatsLeft == 40);
    }

    [Fact]
    public async Task CreateSlot_InThePast_IsRefusedByTheDomain()
    {
        var sam = await app.SignedInAs("sam");
        var start = DateTimeOffset.UtcNow.AddDays(-1);

        var response = await sam.PostAsJsonAsync("/api/slots", new { title = "Yesterday", startsAt = start, endsAt = start.AddHours(1), capacity = 10 }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("slot.starts_in_the_past");
    }

    [Fact]
    public async Task Audit_NewReservation_RecordsWhoCreatedIt()
    {
        var ben = await app.SignedInAs("ben");
        var response = await ben.PostAsJsonAsync($"/api/slots/{DemoData.AnasSlot}/reservations", new { guests = 1 }, Ct);
        var id = await response.Content.ReadFromJsonAsync<Guid>(Ct);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var slot = await db.Slots.Include(s => s.Reservations).SingleAsync(s => s.Id == DemoData.AnasSlot, Ct);

        var reservation = slot.Reservations.Single(r => r.Id == id);
        reservation.CreatedBy.ShouldBe(DemoData.Ben.ToString());
        slot.UpdatedBy.ShouldBe(DemoData.Ben.ToString());
    }

    private sealed record SlotResponse(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, int SeatsLeft);

    private sealed record ReservationResponse(Guid Id, Guid SlotId, string SlotTitle, DateTimeOffset StartsAt, int Guests, string Status);
}
