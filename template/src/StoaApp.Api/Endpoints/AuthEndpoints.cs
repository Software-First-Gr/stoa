using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.BearerToken;
using StoaApp.Api.Http;
using StoaApp.Application.Features.Auth.Commands.SignIn;
using StoaApp.Application.Features.Me.Queries.GetMe;
using Switchboard;

namespace StoaApp.Api.Endpoints;

internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");

        // Answers with an access token (ASP.NET Core's built-in bearer tokens). Clients send it as "Authorization: Bearer ...".
        auth.MapPost("/token", async (SignInCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            if (!result.IsSuccess) return result.ToHttp();

            var user = result.Value;
            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.UserName),
                    new Claim(ClaimTypes.Role, user.Role.ToString()),
                ],
                BearerTokenDefaults.AuthenticationScheme);
            return Results.SignIn(new ClaimsPrincipal(identity), authenticationScheme: BearerTokenDefaults.AuthenticationScheme);
        }).AllowAnonymous();

        app.MapGet("/api/me", async (ISender sender, CancellationToken ct) => (await sender.Send(new GetMeQuery(), ct)).ToHttp())
            .WithTags("Auth")
            .RequireAuthorization();

        return app;
    }
}
