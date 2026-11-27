using SkyCD.Testing;
using Xunit;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var metadata = PluginAssemblyMetadata.Inspect(System.Reflection.Assembly.Load("SkyCD.Plugin.FileFormat.CDCatalogExpert"));

        Assert.NotEmpty(metadata.CapabilityTypes);
    }
}
