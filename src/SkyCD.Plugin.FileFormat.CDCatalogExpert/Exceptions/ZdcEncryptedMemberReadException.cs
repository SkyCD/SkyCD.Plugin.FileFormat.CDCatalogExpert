namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcEncryptedMemberReadException(object? fileName)
    : ZdcEncryptionNotSupportedException($"member '{fileName}' is encrypted.");
