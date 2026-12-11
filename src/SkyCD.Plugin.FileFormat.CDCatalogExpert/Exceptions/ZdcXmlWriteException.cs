using System;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcXmlWriteException(Exception innerException)
    : ZdcFormatException("the catalog XML could not be written.", innerException);
