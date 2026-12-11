namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInflatedSizeLimitException(object? memberName, object? uncompressedCount)
    : ZdcCorruptException($"member '{memberName}' declares {uncompressedCount} inflated bytes, exceeding the safety limit.");
