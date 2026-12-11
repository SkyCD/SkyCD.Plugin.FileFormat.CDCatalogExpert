namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcUnclosedRootException()
    : ZdcFormatException("XML member ended before its root element was closed.");
