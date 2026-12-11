namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMemberNameHasSeparatorException(object? name)
    : ZdcCorruptException($"member name '{name}' contains a path separator.");
