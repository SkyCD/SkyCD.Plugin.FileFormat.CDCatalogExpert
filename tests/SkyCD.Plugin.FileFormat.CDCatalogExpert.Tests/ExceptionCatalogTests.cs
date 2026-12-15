using SkyCD.SDK.Services;
using System;
using System.Linq;
using SkyCD.SDK.Localization;
using Xunit;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests;

public sealed class ExceptionCatalogTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("lt")]
    public void RegistersTranslationsForAllConcreteImportExceptions(string culture)
    {
        var capability = typeof(CDCatalogExpertTranslations);
        var constructor = Assert.Single(capability.GetConstructors());
        Assert.Equal(typeof(ITranslationService), Assert.Single(constructor.GetParameters()).ParameterType);
        var registry = new RecordingRegistry();
        _ = new CDCatalogExpertTranslations(registry);

        var catalog = Assert.IsType<EmbeddedTranslationCatalog>(registry.Catalog);
        var yaml = Assert.IsType<string>(catalog.GetCatalog(culture));
        const string hierarchy = """
            exceptions:
              sky_cd:
                plugin:
                  file_format:
                    cd_catalog_expert:
                      exceptions:
            """;
        Assert.StartsWith(hierarchy.ReplaceLineEndings("\n"), yaml.ReplaceLineEndings("\n"));
        var exceptionTypes = capability.Assembly.GetTypes()
            .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(Exception))).ToArray();
        Assert.NotEmpty(exceptionTypes);
        Assert.All(exceptionTypes, type =>
        {
            var key = ExceptionTranslationKey.FromType(type);
            const string prefix = "exceptions.sky_cd.plugin.file_format.cd_catalog_expert.exceptions.";
            Assert.StartsWith(prefix, key);
            Assert.Contains($"            {key[prefix.Length..]}: \"", yaml);
        });
    }

    private sealed class RecordingRegistry : ITranslationService
    {
        public EmbeddedTranslationCatalog? Catalog { get; private set; }

        public void RegisterCatalog(EmbeddedTranslationCatalog catalog) => Catalog = catalog;

        public System.Collections.Generic.IReadOnlyList<SkyCD.SDK.Capabilities.AutoTranslation.ConfiguredAutomaticTranslator>
            ConfiguredAutomaticTranslators => [];

        public System.Threading.Tasks.Task<string> DoAutomaticTranslatationAsync(string serviceId, string text,
            string? langFrom, string langTo, System.Threading.CancellationToken cancellationToken = default)
            => throw new System.NotSupportedException();
    }
}
