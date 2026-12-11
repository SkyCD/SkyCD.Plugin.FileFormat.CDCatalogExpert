namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMemberKeyPresentException(object? memberName)
    : ZdcEncryptionNotSupportedException($"member file key is present for '{memberName}'.");
