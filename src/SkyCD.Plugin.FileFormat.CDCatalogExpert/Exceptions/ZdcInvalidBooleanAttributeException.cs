namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidBooleanAttributeException(object? field)
    : ZdcFormatException($"attribute '{field}' must be '0' or '1'.");
