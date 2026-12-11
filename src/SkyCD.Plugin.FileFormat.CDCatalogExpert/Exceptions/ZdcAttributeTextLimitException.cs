namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcAttributeTextLimitException(object? name, object? elementName)
    : ZdcFormatException($"attribute '{name}' on '{elementName}' exceeds the text limit.");
