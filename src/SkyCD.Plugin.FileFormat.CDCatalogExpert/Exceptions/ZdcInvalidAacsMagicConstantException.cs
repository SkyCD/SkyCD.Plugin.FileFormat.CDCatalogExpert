namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidAacsMagicConstantException(string memberName)
    : ZdcCorruptException($"member '{memberName}' AACS constant field is not 0x40000000.");
