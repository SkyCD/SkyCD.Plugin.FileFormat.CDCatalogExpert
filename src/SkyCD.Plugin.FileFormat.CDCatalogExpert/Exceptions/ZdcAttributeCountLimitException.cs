namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcAttributeCountLimitException(object? elementName)
    : ZdcFormatException($"element '{elementName}' exceeds the attribute limit.");
