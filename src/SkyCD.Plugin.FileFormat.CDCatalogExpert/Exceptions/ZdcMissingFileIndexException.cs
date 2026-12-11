namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMissingFileIndexException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' has no file-index chain for its stored data.");
