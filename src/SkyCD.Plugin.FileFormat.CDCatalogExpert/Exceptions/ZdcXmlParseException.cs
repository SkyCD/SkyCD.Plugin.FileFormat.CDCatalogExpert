using System;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcXmlParseException(Exception innerException)
    : ZdcFormatException("the catalog XML could not be read.", innerException);
