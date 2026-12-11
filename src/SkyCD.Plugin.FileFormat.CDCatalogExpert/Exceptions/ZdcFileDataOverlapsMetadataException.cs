namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcFileDataOverlapsMetadataException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' file-data chunk overlaps directory or index chunks.");
