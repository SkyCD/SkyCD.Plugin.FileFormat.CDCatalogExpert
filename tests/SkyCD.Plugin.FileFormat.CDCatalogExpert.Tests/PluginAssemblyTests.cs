using SkyCD.SDK.Attributes;
using SkyCD.SDK.Capabilities;
using Xunit;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var assembly = System.Reflection.Assembly.Load("SkyCD.Plugin.FileFormat.CDCatalogExpert");
        Assert.Contains(assembly.GetTypes(), type => !type.IsAbstract &&
            typeof(IPluginCapability).IsAssignableFrom(type));
        Assert.Contains(assembly.GetCustomAttributesData(),
            attribute => attribute.AttributeType == typeof(PluginIdAttribute));
    }
}
