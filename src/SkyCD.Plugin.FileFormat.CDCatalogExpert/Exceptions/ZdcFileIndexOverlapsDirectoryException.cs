namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcFileIndexOverlapsDirectoryException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' file-index chunk overlaps the directory tree.");
