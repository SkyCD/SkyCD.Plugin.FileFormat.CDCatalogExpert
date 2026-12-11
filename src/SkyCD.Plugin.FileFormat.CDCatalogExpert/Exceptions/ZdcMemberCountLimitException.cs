namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMemberCountLimitException(object? entryCount)
    : ZdcCorruptException($"member count {entryCount} exceeds the safety limit.");
