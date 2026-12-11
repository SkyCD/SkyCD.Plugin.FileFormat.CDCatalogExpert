namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcDirectoryChecksumMismatchException()
    : ZdcCorruptException("directory-tree chunk fails checksum validation.");
