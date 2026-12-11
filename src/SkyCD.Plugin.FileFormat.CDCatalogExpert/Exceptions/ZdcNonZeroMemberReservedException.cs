namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcNonZeroMemberReservedException()
    : ZdcCorruptException("member reserved field is not zero.");
