namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidProfileSignatureException()
    : ZdcCorruptException("missing container profile signature.");
