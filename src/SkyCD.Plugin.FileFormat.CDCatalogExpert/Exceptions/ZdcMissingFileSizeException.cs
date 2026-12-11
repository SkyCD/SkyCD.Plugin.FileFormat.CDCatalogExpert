namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMissingFileSizeException(object? name)
    : ZdcFormatException($"file entry '{name}' is missing required attribute 'S'.");
