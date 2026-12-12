namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;

public sealed class ZdcEntryRequiresDiscException(string entryName)
    : ZdcFormatException($"entry '{entryName}' must belong to a disc.");
