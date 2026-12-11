namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcNonAsciiReadMemberNameException()
    : ZdcCorruptException("member name is not ASCII.");
