namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcNonAsciiWriteMemberNameException(object? fileName)
    : ZdcCorruptException($"member name '{fileName}' is not ASCII.");
