using System.Reflection;
using StoaApp.Application;
using StoaApp.Domain.Common;
using StoaApp.Infrastructure.Persistence;

namespace Architecture.Tests;

/// <summary>
/// The layering, as tests. A reference that crosses a layer the wrong way fails the build's test run the day it is
/// added, instead of being found in a review months later. Plain reflection: no library to learn.
/// </summary>
public sealed class LayerTests
{
    private static readonly Assembly Domain = typeof(Entity<>).Assembly;
    private static readonly Assembly Application = typeof(ApplicationMarker).Assembly;
    private static readonly Assembly Infrastructure = typeof(AppDbContext).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    private static string Prefix => Domain.GetName().Name![..Domain.GetName().Name!.LastIndexOf('.')];

    private static string[] OwnReferences(Assembly assembly) =>
        [.. assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith(Prefix + ".", StringComparison.Ordinal)).Order()];

    private static string[] PackageReferences(Assembly assembly) =>
        [.. assembly.GetReferencedAssemblies().Select(a => a.Name!)
            .Where(n => !n.StartsWith(Prefix + ".", StringComparison.Ordinal) && !n.StartsWith("System", StringComparison.Ordinal) && n != "netstandard")];

    [Fact]
    public void Domain_ReferencesOnlyCommon() => OwnReferences(Domain).ShouldBe([$"{Prefix}.Common"]);

    [Fact]
    public void Domain_UsesNoPackages() => PackageReferences(Domain).ShouldBeEmpty();

    [Fact]
    public void Application_DoesNotReferenceInfrastructureOrApi() =>
        OwnReferences(Application).ShouldBeSubsetOf([$"{Prefix}.Common", $"{Prefix}.Domain"]);

    [Fact]
    public void Infrastructure_DoesNotReferenceApi() =>
        OwnReferences(Infrastructure).ShouldNotContain(Api.GetName().Name!);

    [Fact]
    public void DomainEntities_HaveNoPublicSetters()
    {
        var offenders = Domain.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Namespace?.Contains(".Aggregates", StringComparison.Ordinal) == true)
            .SelectMany(t => t.GetProperties().Where(p => p.SetMethod is { IsPublic: true } && p.DeclaringType == t).Select(p => $"{t.Name}.{p.Name}"));

        offenders.ShouldBeEmpty("Change state through methods that enforce the rules, not through setters.");
    }
}
