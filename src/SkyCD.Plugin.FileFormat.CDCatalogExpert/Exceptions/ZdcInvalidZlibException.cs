namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidZlibException(object? memberName, object? detail)
    : ZdcCorruptException($"member '{memberName}' zlib stream is invalid: {detail}");
