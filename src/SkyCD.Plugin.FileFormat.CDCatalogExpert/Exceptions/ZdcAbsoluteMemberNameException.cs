namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcAbsoluteMemberNameException(object? name)
    : ZdcCorruptException($"member name '{name}' is an absolute path.");
