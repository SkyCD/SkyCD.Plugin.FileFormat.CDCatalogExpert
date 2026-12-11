namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcTruncatedDirectoryTreeException()
    : ZdcCorruptException("directory tree ends before all declared members were read.");
