using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using StoaApp.Application.Behaviors;
using StoaApp.Application.Mapping;
using Switchboard;

namespace StoaApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSwitchboard(cfg => cfg
            .RegisterServicesFromAssemblyContaining<ApplicationMarker>()
            .AddOpenBehavior(typeof(ValidationBehavior<,>)));

        // Fails at startup if a request has no handler, two handlers, or a behavior that would silently skip it.
        services.ValidateSwitchboard();

        services.AddValidatorsFromAssemblyContaining<ApplicationMarker>(includeInternalTypes: true);
        services.AddSingleton(MappingConfig.Create());
        return services;
    }
}

/// <summary>Points at this assembly for scanning and for the architecture tests.</summary>
public sealed class ApplicationMarker;
