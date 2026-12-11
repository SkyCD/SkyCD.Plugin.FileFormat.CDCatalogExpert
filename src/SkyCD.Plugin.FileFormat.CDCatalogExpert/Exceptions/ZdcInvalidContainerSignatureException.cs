namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcInvalidContainerSignatureException()
    : ZdcCorruptException("missing container signature; not a CD Catalog Expert catalog.");
