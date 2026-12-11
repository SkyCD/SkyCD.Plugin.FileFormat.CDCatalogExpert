namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcContainerKeyPresentException()
    : ZdcEncryptionNotSupportedException("container key is present.");
