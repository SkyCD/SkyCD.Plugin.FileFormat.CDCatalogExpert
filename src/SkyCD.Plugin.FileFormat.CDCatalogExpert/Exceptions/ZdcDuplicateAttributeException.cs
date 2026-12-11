namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcDuplicateAttributeException(object? elementName, object? name)
    : ZdcFormatException($"element '{elementName}' has a duplicate attribute '{name}'.");
