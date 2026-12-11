namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcNonZeroDirectoryPaddingException()
    : ZdcCorruptException("directory-tree chunk has non-zero unused bytes.");
