namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMissingDiscTreeException(object? name, object? treeName)
    : ZdcFormatException($"disc '{name}' references missing disc-tree member '{treeName}'.");
