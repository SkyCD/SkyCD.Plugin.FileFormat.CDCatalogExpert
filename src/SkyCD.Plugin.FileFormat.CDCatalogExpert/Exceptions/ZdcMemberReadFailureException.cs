namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcMemberReadFailureException(object? memberName, object? detail)
    : ZdcCorruptException($"member '{memberName}' {detail}");
