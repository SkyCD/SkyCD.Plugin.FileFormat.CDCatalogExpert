namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidDiscGuidException(object? guid)
    : ZdcFormatException($"disc reference '{guid}' is not a valid GUID.");
