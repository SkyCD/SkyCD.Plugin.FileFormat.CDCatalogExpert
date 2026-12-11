using System;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

/// <summary>
/// Raised when a CD Catalog Expert catalog XML member violates the documented
/// index or disc-tree grammar.
/// </summary>
public abstract class ZdcFormatException(string detail, Exception? innerException = null)
    : InvalidOperationException($"CD Catalog Expert catalog is malformed: {detail}", innerException);
