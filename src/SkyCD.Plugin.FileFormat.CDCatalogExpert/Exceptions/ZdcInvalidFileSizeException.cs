namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidFileSizeException(object? name, object? size)
    : ZdcFormatException($"file entry '{name}' has an invalid unsigned size '{size}'.");
