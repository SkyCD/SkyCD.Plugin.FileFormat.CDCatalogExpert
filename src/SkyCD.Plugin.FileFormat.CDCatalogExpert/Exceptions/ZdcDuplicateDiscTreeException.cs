namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcDuplicateDiscTreeException(object? treeName)
    : ZdcFormatException($"disc-tree member '{treeName}' is referenced more than once.");
