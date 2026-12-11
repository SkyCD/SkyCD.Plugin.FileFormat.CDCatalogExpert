namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcEncryptedMemberWriteException(object? fileName)
    : ZdcCorruptException($"cannot write encrypted member '{fileName}'.");
