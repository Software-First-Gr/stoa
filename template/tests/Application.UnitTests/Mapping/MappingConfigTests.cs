using StoaApp.Application.Mapping;

namespace Application.UnitTests.Mapping;

public sealed class MappingConfigTests
{
    /// <summary>A mapping that cannot be built fails here, not on the first request in production.</summary>
    [Fact]
    public void Create_EveryMapping_Compiles() => Should.NotThrow(() => MappingConfig.Create());
}
