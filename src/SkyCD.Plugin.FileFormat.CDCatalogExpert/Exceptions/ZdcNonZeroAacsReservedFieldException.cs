namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcNonZeroAacsReservedFieldException(string memberName)
    : ZdcCorruptException($"member '{memberName}' AACS reserved field is not zero.");
