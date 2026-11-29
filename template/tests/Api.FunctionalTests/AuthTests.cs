using System.Net;
using Api.FunctionalTests.Infrastructure;
using StoaApp.Infrastructure.Persistence;

namespace Api.FunctionalTests;

[Collection(ApiCollection.Name)]
public sealed class AuthTests(ApiFactory app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Token_RightPassword_SignsIn()
    {
        var client = await app.SignedInAs("ana");

        var me = await client.GetFromJsonAsync<MeResponse>("/api/me", Ct);

        me!.UserId.ShouldBe(DemoData.Ana.ToString());
        me.Role.ShouldBe("Customer");
    }

    [Theory]
    [InlineData("ana", "wrong")]
    [InlineData("nobody", DemoData.Password)]
    public async Task Token_WrongNameOrPassword_IsTheSameAnswer(string userName, string password)
    {
        var response = await app.CreateClient().PostAsJsonAsync("/api/auth/token", new { userName, password }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("auth.wrong_credentials");
    }

    [Fact]
    public async Task Token_EmptyFields_IsAValidationProblem()
    {
        var response = await app.CreateClient().PostAsJsonAsync("/api/auth/token", new { userName = "", password = "" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadAsStringAsync(Ct);
        body.ShouldContain("UserName");
        body.ShouldContain("Password");
    }

    [Fact]
    public async Task Health_DatabaseUp_IsHealthy()
    {
        var response = await app.CreateClient().GetAsync("/health", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private sealed record MeResponse(string UserId, string Role);
}
