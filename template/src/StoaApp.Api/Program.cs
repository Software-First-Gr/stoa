using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.BearerToken;
using StoaApp.Api.Endpoints;
using StoaApp.Api.Http;
using StoaApp.Application;
using StoaApp.Application.Abstractions;
using StoaApp.Common.Enums;
using StoaApp.Infrastructure;
using StoaApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddInfrastructure();
builder.Services.AddApplication();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddProblemDetails();
// Enums travel as names ("Customer"), not numbers: readable, and safe when members are reordered.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
    .AddBearerToken(o => o.BearerTokenExpiration = TimeSpan.FromHours(8));
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Customer, p => p.RequireRole(nameof(EnRole.Customer)))
    .AddPolicy(Policies.Staff, p => p.RequireRole(nameof(EnRole.Staff)))
    // Secure by default: an endpoint nobody marked is closed, not open. Public endpoints say AllowAnonymous().
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    await PrepareDatabaseAsync(app);
}

app.MapDefaultEndpoints();
app.MapAuthEndpoints();
#if (sample)
app.MapSlotEndpoints();
app.MapReservationEndpoints();
#endif

await app.RunAsync();

// Development only: apply migrations and add the demo users, so F5 on the AppHost gives a working app.
// Production applies migrations as a deploy step (dotnet ef migrations bundle), never on startup.
static async Task PrepareDatabaseAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), TimeProvider.System);
}

/// <summary>Visible to the functional tests' WebApplicationFactory.</summary>
public partial class Program;
