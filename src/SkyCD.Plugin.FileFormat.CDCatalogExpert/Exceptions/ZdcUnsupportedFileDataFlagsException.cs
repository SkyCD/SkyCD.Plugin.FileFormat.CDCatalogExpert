namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcUnsupportedFileDataFlagsException(object? fileName, ulong flags)
    : ZdcCorruptException($"member '{fileName}' has unsupported file-data flags 0x{flags:X8}.");
