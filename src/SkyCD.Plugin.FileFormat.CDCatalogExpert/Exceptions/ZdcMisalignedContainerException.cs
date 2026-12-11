namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMisalignedContainerException()
    : ZdcCorruptException("container length does not align to the chunk grid.");
