namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcRevisitedFileIndexException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' revisits a file-index chunk.");
