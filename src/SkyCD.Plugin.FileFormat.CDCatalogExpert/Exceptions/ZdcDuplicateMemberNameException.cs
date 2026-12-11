namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcDuplicateMemberNameException(object? name)
    : ZdcCorruptException($"duplicate member name '{name}'.");
