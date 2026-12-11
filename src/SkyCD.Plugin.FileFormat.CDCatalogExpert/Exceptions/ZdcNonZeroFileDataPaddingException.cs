namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcNonZeroFileDataPaddingException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' has non-zero padding after the stored bytes.");
