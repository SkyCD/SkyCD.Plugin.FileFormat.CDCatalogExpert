namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcStoredSizeLimitException()
    : ZdcCorruptException("member stored length exceeds the safety limit.");
