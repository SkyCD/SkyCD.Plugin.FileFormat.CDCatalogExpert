namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidMemberXmlException(object? fileName, object? detail)
    : ZdcCorruptException($"member '{fileName}' is not well-formed XML: {detail}");
