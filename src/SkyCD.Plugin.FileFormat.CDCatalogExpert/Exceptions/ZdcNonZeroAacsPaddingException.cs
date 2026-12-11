namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcNonZeroAacsPaddingException(object? memberName)
    : ZdcCorruptException($"member '{memberName}' has non-zero AACS padding.");
