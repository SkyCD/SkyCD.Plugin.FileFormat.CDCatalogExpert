namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidWindows1252Exception()
    : ZdcFormatException("XML member contains bytes that are not valid Windows-1252.");
