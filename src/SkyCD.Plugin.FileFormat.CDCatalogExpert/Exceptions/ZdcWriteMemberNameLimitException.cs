namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcWriteMemberNameLimitException(object? fileName)
    : ZdcCorruptException($"member name '{fileName}' exceeds the 287-byte limit.");
