namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcEmptyChainedMemberException(object? fileName)
    : ZdcCorruptException($"member '{fileName}' declares chained data but zero stored length.");
