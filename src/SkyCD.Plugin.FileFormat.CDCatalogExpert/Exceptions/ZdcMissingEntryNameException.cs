namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMissingEntryNameException(object? elementName)
    : ZdcFormatException($"element '{elementName}' is missing required attribute 'N'.");
