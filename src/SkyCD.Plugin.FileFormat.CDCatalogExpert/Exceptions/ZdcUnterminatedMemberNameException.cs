namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcUnterminatedMemberNameException()
    : ZdcCorruptException("member name has no NUL terminator.");
