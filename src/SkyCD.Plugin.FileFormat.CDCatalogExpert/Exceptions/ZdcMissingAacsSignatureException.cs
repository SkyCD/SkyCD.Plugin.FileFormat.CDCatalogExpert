namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMissingAacsSignatureException(object? memberName)
    : ZdcCorruptException($"member '{memberName}' is missing the AACS signature.");
