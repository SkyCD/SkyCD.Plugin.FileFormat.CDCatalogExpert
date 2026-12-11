namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcEmptyIndexException(object? indexMemberName)
    : ZdcFormatException($"required index member '{indexMemberName}' is empty.");
