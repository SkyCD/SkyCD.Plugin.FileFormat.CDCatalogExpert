namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcUnexpectedRootException(object? expected)
    : ZdcFormatException($"expected root element '{expected}'.");
