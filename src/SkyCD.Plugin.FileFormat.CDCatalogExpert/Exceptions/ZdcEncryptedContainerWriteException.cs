namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcEncryptedContainerWriteException()
    : ZdcCorruptException("cannot write an encrypted container.");
