namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcUnsupportedGroupEntryException(object? entryType)
    : ZdcFormatException($"unsupported group entry '{entryType}'.");
