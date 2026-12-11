namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcRevisitedDirectoryChunkException()
    : ZdcCorruptException("directory-tree chunk visited twice.");
