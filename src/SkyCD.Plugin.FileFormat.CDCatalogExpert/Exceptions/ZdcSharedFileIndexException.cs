namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcSharedFileIndexException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' shares a file-index chunk with another member.");
