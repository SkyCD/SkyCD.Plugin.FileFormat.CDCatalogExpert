namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcUnsupportedAacsCompressionException(string memberName)
    : ZdcCorruptException($"member '{memberName}' unsupported AACS compression field; only ZDC field 5 is supported.");
