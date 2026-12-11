namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcAacsCompressedLengthMismatchException(string memberName)
    : ZdcCorruptException($"member '{memberName}' AACS compressed length disagrees with the stored member length.");
