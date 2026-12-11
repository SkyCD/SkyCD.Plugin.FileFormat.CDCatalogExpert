namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcXmlElementLimitException(object? maxXmlElements)
    : ZdcFormatException($"XML member exceeds the {maxXmlElements}-element limit.");
