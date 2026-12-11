namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMissingDiscReferenceException(object? elementName)
    : ZdcFormatException($"element '{elementName}' is missing required disc reference 'F'.");
