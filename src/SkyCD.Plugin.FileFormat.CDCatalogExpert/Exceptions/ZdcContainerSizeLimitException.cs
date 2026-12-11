namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcContainerSizeLimitException()
    : ZdcCorruptException("container size exceeds the safety limit.");
