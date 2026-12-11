namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMissingIndexException(object? indexMemberName)
    : ZdcFormatException($"required index member '{indexMemberName}' is missing.");
