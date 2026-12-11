namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcDuplicateFileDataChunkException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' references a file-data chunk twice.");
