using SkyCD.SDK.Localization;
using System;
using SkyCD.SDK.Plugins;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert;

public sealed class CDCatalogExpertTranslations : IPluginCapability
{
    public CDCatalogExpertTranslations(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(CDCatalogExpertTranslations).Assembly,
            "SkyCD.Plugin.FileFormat.CDCatalogExpert.Translations."));
    }
}
