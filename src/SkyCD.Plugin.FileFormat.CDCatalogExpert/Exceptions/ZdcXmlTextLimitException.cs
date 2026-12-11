namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcXmlTextLimitException()
    : ZdcFormatException("XML text value exceeds the safety limit.");
