namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcFileDataChecksumMismatchException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' file-data chunk fails checksum validation.");
