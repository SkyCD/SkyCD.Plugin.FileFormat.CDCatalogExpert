namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcTruncatedAacsHeaderException(string memberName)
    : ZdcCorruptException($"member '{memberName}' wrapped payload is shorter than the AACS header.");
