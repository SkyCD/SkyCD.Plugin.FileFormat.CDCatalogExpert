namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcUnsupportedCatalogEntryException(object? entryType)
    : ZdcFormatException($"unsupported catalog entry '{entryType}'.");
