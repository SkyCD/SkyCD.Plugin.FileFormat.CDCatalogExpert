namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcTruncatedStoredDataException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' stored data is truncated.");
