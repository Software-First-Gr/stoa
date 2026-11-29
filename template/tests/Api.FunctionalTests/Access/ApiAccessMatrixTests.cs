using System.Net;
using Api.FunctionalTests.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Api.FunctionalTests.Access;

/// <summary>
/// The inventory keeps the matrix honest (every endpoint has an audience and a call), and one test per persona
/// makes every call and reports every difference from the spec at once.
/// </summary>
[Collection(ApiCollection.Name)]
[Trait("Category", "AccessMatrix")]
public sealed class ApiAccessMatrixTests(ApiFactory app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    private string[] MappedEndpoints() =>
    [
        .. app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["*"])
                .Select(m => $"{m} {Normalize(e.RoutePattern.RawText)}"))
            .Distinct().Order(),
    ];

    private static string Normalize(string? route) => route is null or "/" ? "/" : "/" + route.Trim('/');

    [Fact]
    public void Inventory_EveryEndpoint_HasAnAudience()
    {
        var missing = MappedEndpoints().Where(e => !ApiAccessMatrix.Spec.ContainsKey(e)).ToList();
        missing.ShouldBeEmpty($"New endpoint(s) with no audience. Ask who should be able to call them:\n  {string.Join("\n  ", missing)}\nMapped: {string.Join(", ", MappedEndpoints())}");
    }

    [Fact]
    public void Inventory_Spec_HasNoStaleEndpoints() =>
        ApiAccessMatrix.Spec.Keys.Except(MappedEndpoints()).ShouldBeEmpty("The spec lists endpoints the app no longer has.");

    [Fact]
    public void Inventory_EveryEndpoint_HasAVisit() =>
        ApiAccessMatrix.Spec.Keys.Except(ApiAccessMatrix.Visits().Select(v => v.Endpoint)).ShouldBeEmpty();

    [Fact]
    public void Inventory_Visits_HaveUniqueLabelsAndConcreteUrls()
    {
        var visits = ApiAccessMatrix.Visits();
        visits.Select(v => v.Label).ShouldBeUnique();
        visits.Where(v => v.Url.Contains('{', StringComparison.Ordinal)).ShouldBeEmpty();
    }

    [Fact]
    public void Inventory_OwnRecordEndpoints_HaveAVisitPerOwner()
    {
        var owners = ApiAccessMatrix.Users.Keys.Where(p => p != Persona.Staff).ToHashSet();
        foreach (var endpoint in ApiAccessMatrix.Spec.Where(s => s.Value.OwnRecordsOnly).Select(s => s.Key))
            ApiAccessMatrix.Visits().Where(v => v.Endpoint == endpoint).Select(v => v.Owner!.Value).ToHashSet().SetEquals(owners)
                .ShouldBeTrue($"{endpoint} needs one visit per owner, so 'someone else's record' gets checked.");
    }

    [Fact]
    public void Inventory_KnownGaps_PointAtRealVisitsAndGiveAReason()
    {
        var labels = ApiAccessMatrix.Visits().ToDictionary(v => v.Label);
        foreach (var ((persona, label), (actual, why)) in ApiAccessMatrix.KnownGaps)
        {
            labels.ShouldContainKey(label);
            actual.ShouldNotBe(ApiAccessMatrix.Expected(persona, labels[label]), "A known gap must differ from the spec.");
            why.ShouldNotBeNullOrWhiteSpace();
        }
    }

    public static TheoryData<Persona> Personas => [.. Enum.GetValues<Persona>()];

    [Theory]
    [MemberData(nameof(Personas))]
    public async Task EveryEndpoint_MatchesTheSpec(Persona persona)
    {
        await app.ResetAsync();
        var client = persona == Persona.Anonymous ? app.CreateClient() : await app.SignedInAs(ApiAccessMatrix.Users[persona]);

        var problems = new List<string>();
        foreach (var visit in ApiAccessMatrix.Visits())
        {
            var actual = Judge(await Call(client, visit));
            var expected = ApiAccessMatrix.Expected(persona, visit);
            var said = $"{visit}: expected {expected}, got {actual}";

            if (ApiAccessMatrix.KnownGaps.TryGetValue((persona, visit.Label), out var gap))
            {
                if (actual == expected) problems.Add($"FIXED   {visit} now matches the spec ({actual}). Delete its line from KnownGaps.");
                else if (actual != gap.Actual) problems.Add($"CHANGED {said}; the known gap said {gap.Actual}");
            }
            else if (actual != expected)
            {
                problems.Add($"NEW     {said}");
            }
        }

        problems.ShouldBeEmpty($"{persona}: {problems.Count} difference(s) from the spec\n  {string.Join("\n  ", problems)}");
    }

    private Task<HttpResponseMessage> Call(HttpClient client, Visit visit) => visit.Method switch
    {
        "GET" or "*" => client.GetAsync(visit.Url, Ct),
        "POST" => visit.Body is null ? client.PostAsync(visit.Url, null, Ct) : client.PostAsJsonAsync(visit.Url, visit.Body, Ct),
        _ => throw new NotSupportedException(visit.Method),
    };

    private static Outcome Judge(HttpResponseMessage response) => response.StatusCode switch
    {
        HttpStatusCode.Unauthorized => Outcome.Unauthorized,
        HttpStatusCode.Forbidden => Outcome.Forbidden,
        HttpStatusCode.NotFound => Outcome.NotFound,
        >= HttpStatusCode.InternalServerError => Outcome.Broken,
        _ => Outcome.Reaches,
    };
}
