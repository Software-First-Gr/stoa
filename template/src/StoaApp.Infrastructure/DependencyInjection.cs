using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using StoaApp.Application.Abstractions;
using StoaApp.Infrastructure.Identity;
using StoaApp.Infrastructure.Persistence;

namespace StoaApp.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The connection string name. Aspire's AppHost provides it as <c>ConnectionStrings:db</c>.</summary>
    public const string DatabaseName = "db";

    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(DatabaseName)
            ?? throw new InvalidOperationException($"Connection string '{DatabaseName}' is missing. Run the AppHost, or set ConnectionStrings__{DatabaseName}.");

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<AuditingInterceptor>();
        builder.Services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(connectionString)
            .AddInterceptors(sp.GetRequiredService<AuditingInterceptor>()));
        builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database", tags: ["ready"]);
        builder.Services.AddOpenTelemetry().WithTracing(t => t.AddNpgsql());
        return builder;
    }
}
