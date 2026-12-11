namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcChunkOutsideContainerException(object? what, object? chunk)
    : ZdcCorruptException($"{what} {chunk} is outside the container.");
