namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcTruncatedInflatedMemberException(object? memberName)
    : ZdcCorruptException($"member '{memberName}' zlib stream ends before the declared inflated length.");
