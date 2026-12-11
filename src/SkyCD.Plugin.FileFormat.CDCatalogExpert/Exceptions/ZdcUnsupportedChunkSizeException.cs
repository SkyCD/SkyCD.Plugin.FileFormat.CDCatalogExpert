namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcUnsupportedChunkSizeException(object? chunkSize, object? chunkSize2)
    : ZdcCorruptException($"unsupported chunk size {chunkSize}; only {chunkSize2} is supported.");
