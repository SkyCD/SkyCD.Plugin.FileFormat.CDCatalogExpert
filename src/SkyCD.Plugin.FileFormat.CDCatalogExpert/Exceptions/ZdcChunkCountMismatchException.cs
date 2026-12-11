namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcChunkCountMismatchException()
    : ZdcCorruptException("declared chunk count disagrees with the container length.");
