namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcAacsWrapperSizeMismatchException(string memberName)
    : ZdcCorruptException($"member '{memberName}' AACS wrapper size disagrees with the stored member length.");
