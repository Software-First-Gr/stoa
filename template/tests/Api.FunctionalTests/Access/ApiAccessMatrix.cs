using StoaApp.Infrastructure.Persistence;

namespace Api.FunctionalTests.Access;

public enum Persona { Anonymous, CustomerA, CustomerB, Staff }

/// <summary>What a call ends in, as far as access goes. 400 and 409 count as <see cref="Reaches"/>: the caller got past the door.</summary>
public enum Outcome { Reaches, Unauthorized, Forbidden, NotFound, Broken }

/// <summary>Who may call an endpoint. <paramref name="OwnRecordsOnly"/>: owners and staff reach it; anyone else gets 404.</summary>
public sealed record Audience(Persona[] Allowed, bool OwnRecordsOnly = false);

/// <summary>One concrete call. <paramref name="Owner"/> is set for calls on someone's own record. A "*" endpoint accepts any method and is called with GET.</summary>
public sealed record Visit(string Endpoint, string Url, string Label, object? Body = null, Persona? Owner = null)
{
    public string Method => Endpoint[..Endpoint.IndexOf(' ', StringComparison.Ordinal)];

    public override string ToString() => $"{Endpoint} ({Label})";
}

/// <summary>
/// The access matrix for the API: who may call which endpoint, written down as data and checked for every persona
/// on every run. The pattern comes from no-qa-team (github.com/Software-First-Gr/no-qa-team).
/// <para>
/// Rule 1: <see cref="Spec"/> is written from what the product owner says, never read back from the endpoints'
/// RequireAuthorization calls. A spec copied from the code agrees with the code by construction and finds nothing.
/// </para>
/// </summary>
public static class ApiAccessMatrix
{
    private static readonly Persona[] Everyone = [Persona.Anonymous, Persona.CustomerA, Persona.CustomerB, Persona.Staff];
    private static readonly Persona[] SignedIn = [Persona.CustomerA, Persona.CustomerB, Persona.Staff];
#if (sample)
    private static readonly Persona[] Customers = [Persona.CustomerA, Persona.CustomerB];
#endif

    /// <summary>Who signs in as each persona. Ids and passwords come from the demo data.</summary>
    public static readonly IReadOnlyDictionary<Persona, string> Users = new Dictionary<Persona, string>
    {
        [Persona.CustomerA] = "ana",
        [Persona.CustomerB] = "ben",
        [Persona.Staff] = "sam",
    };

    /// <summary>The spec: every endpoint, and who may call it.</summary>
    public static readonly IReadOnlyDictionary<string, Audience> Spec = new Dictionary<string, Audience>
    {
        ["* /health"] = new(Everyone),
        ["* /alive"] = new(Everyone),
        ["POST /api/auth/token"] = new(Everyone),
        ["GET /api/me"] = new(SignedIn),
#if (sample)
        ["GET /api/slots"] = new(Everyone),
        ["POST /api/slots"] = new([Persona.Staff]),
        ["POST /api/slots/{slotId:guid}/reservations"] = new(Customers),
        ["GET /api/reservations/mine"] = new(Customers),
        ["GET /api/reservations/{id:guid}"] = new([], OwnRecordsOnly: true),
        ["POST /api/reservations/{id:guid}/cancel"] = new([], OwnRecordsOnly: true),
#endif
    };

    /// <summary>Every endpoint as concrete calls. Own-record endpoints get one call per owner.</summary>
    public static IReadOnlyList<Visit> Visits()
    {
#if (sample)
        var start = DateTimeOffset.UtcNow.AddDays(30);
#endif
        return
        [
            new("* /health", "/health", "health"),
            new("* /alive", "/alive", "alive"),
            new("POST /api/auth/token", "/api/auth/token", "sign in", new { userName = "ana", password = DemoData.Password }),
            new("GET /api/me", "/api/me", "me"),
#if (sample)
            new("GET /api/slots", "/api/slots", "open slots"),
            new("POST /api/slots", "/api/slots", "new slot", new { title = "Matrix slot", startsAt = start, endsAt = start.AddHours(1), capacity = 10 }),
            new("POST /api/slots/{slotId:guid}/reservations", $"/api/slots/{DemoData.AnasSlot}/reservations", "book", new { guests = 1 }),
            new("GET /api/reservations/mine", "/api/reservations/mine", "my reservations"),
            new("GET /api/reservations/{id:guid}", $"/api/reservations/{DemoData.AnasReservation}", "ana's reservation", Owner: Persona.CustomerA),
            new("GET /api/reservations/{id:guid}", $"/api/reservations/{DemoData.BensReservation}", "ben's reservation", Owner: Persona.CustomerB),
            // Cancels last: they change data that the calls above read.
            new("POST /api/reservations/{id:guid}/cancel", $"/api/reservations/{DemoData.AnasReservation}/cancel", "cancel ana's", Owner: Persona.CustomerA),
            new("POST /api/reservations/{id:guid}/cancel", $"/api/reservations/{DemoData.BensReservation}/cancel", "cancel ben's", Owner: Persona.CustomerB),
#endif
        ];
    }

    /// <summary>
    /// Differences from the spec you know about and cannot fix yet: (persona, visit label) → (what really happens, why).
    /// Starts empty. A new difference fails the run; so does a gap that got fixed, until its line is deleted.
    /// </summary>
    public static readonly IReadOnlyDictionary<(Persona Persona, string Visit), (Outcome Actual, string Why)> KnownGaps =
        new Dictionary<(Persona, string), (Outcome, string)>();

    public static Outcome Expected(Persona persona, Visit visit)
    {
        var audience = Spec[visit.Endpoint];
        if (audience.OwnRecordsOnly)
        {
            if (persona == Persona.Anonymous) return Outcome.Unauthorized;
            return persona == Persona.Staff || persona == visit.Owner ? Outcome.Reaches : Outcome.NotFound;
        }

        if (audience.Allowed.Contains(persona)) return Outcome.Reaches;
        return persona == Persona.Anonymous ? Outcome.Unauthorized : Outcome.Forbidden;
    }
}
