namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidDecimalAttributeException(object? field, object? raw)
    : ZdcFormatException($"attribute '{field}' has an invalid signed decimal value '{raw}'.");
