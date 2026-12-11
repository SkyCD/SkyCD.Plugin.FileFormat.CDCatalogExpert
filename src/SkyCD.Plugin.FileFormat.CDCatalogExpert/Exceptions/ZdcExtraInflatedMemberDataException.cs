namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcExtraInflatedMemberDataException(object? memberName)
    : ZdcCorruptException($"member '{memberName}' zlib stream holds data past the declared inflated length.");
