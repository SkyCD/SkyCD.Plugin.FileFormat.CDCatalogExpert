namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidJpegException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' is not a valid JPEG payload.");
