namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidAacsRequiredOneException(string memberName)
    : ZdcCorruptException($"member '{memberName}' AACS constant field is not one.");
