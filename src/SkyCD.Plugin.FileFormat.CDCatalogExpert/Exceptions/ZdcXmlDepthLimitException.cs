namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcXmlDepthLimitException(object? maxXmlDepth)
    : ZdcFormatException($"XML nesting exceeds the {maxXmlDepth}-level limit.");
