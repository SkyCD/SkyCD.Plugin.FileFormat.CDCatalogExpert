namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMemberCrcMismatchException(object? memberName)
    : ZdcCorruptException($"member '{memberName}' fails CRC validation.");
