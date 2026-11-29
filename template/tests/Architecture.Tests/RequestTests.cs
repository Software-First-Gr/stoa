using FluentValidation;
using StoaApp.Application;
using StoaApp.Common.Results;
using Switchboard;

namespace Architecture.Tests;

/// <summary>Conventions for commands and queries that the compiler cannot check.</summary>
public sealed class RequestTests
{
    private static readonly Type[] Requests =
    [
        .. typeof(ApplicationMarker).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>))),
    ];

    [Fact]
    public void Requests_Exist() => Requests.ShouldNotBeEmpty();

    [Fact]
    public void EveryRequest_IsNamedCommandOrQuery() =>
        Requests.Where(t => !t.Name.EndsWith("Command", StringComparison.Ordinal) && !t.Name.EndsWith("Query", StringComparison.Ordinal))
            .Select(t => t.Name).ShouldBeEmpty("A request is a Command (changes something) or a Query (only reads).");

    /// <summary>A command without a validator trusts its input. That is how bad data gets into the database.</summary>
    [Fact]
    public void EveryCommand_HasAValidator()
    {
        var validated = typeof(ApplicationMarker).Assembly.GetTypes()
            .SelectMany(t => t.BaseType is { IsGenericType: true } b && b.GetGenericTypeDefinition() == typeof(AbstractValidator<>) ? [b.GetGenericArguments()[0]] : Array.Empty<Type>())
            .ToHashSet();

        Requests.Where(t => t.Name.EndsWith("Command", StringComparison.Ordinal) && !validated.Contains(t))
            .Select(t => t.Name).ShouldBeEmpty();
    }

    /// <summary>Every request returns a result, so the validation behavior runs for every one of them.</summary>
    [Fact]
    public void EveryRequest_ReturnsAResult() =>
        Requests.Select(t => (t.Name, Response: t.GetInterfaces().Single(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>)).GetGenericArguments()[0]))
            .Where(x => !typeof(Result).IsAssignableFrom(x.Response))
            .Select(x => x.Name).ShouldBeEmpty();

    [Fact]
    public void Handlers_AreSealed() =>
        typeof(ApplicationMarker).Assembly.GetTypes()
            .Where(t => t.Name.EndsWith("Handler", StringComparison.Ordinal) && t.IsClass && !t.IsSealed)
            .Select(t => t.Name).ShouldBeEmpty();
}
