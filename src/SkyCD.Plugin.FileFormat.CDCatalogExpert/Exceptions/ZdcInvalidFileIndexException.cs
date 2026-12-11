namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidFileIndexException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' has an invalid file-index chunk reference.");
