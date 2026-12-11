namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcParentMemberNameException()
    : ZdcCorruptException("member name '..' is not allowed.");
