using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoaApp.Application.Abstractions;
using StoaApp.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Api.FunctionalTests.Infrastructure;

/// <summary>
/// The real app on a real PostgreSQL, started once for all functional tests. Each test that changes data starts
/// with <see cref="ResetAsync"/>, so tests never depend on each other's leftovers.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        await ResetAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:db", _postgres.GetConnectionString());
    }

    /// <summary>Empties every table and puts the demo data back.</summary>
    public async Task ResetAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tables = string.Join(", ", db.Model.GetEntityTypes().Select(t => t.GetTableName()).Where(t => t is not null).Distinct().Select(t => $"\"{t}\""));
#pragma warning disable EF1002 // Table names come from the EF model, not from input.
        await db.Database.ExecuteSqlRawAsync($"TRUNCATE {tables} CASCADE");
#pragma warning restore EF1002
        await DemoData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), TimeProvider.System);
    }

    /// <summary>A client signed in through the real token endpoint, with the real password. No test-only shortcuts.</summary>
    public async Task<HttpClient> SignedInAs(string userName, string password = DemoData.Password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/token", new { userName, password });
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return client;
    }

    private sealed record TokenResponse(string AccessToken);
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
