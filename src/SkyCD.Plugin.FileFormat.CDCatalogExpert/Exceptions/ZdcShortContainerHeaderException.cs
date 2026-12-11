namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcShortContainerHeaderException()
    : ZdcCorruptException("container is shorter than the 364-byte header.");
