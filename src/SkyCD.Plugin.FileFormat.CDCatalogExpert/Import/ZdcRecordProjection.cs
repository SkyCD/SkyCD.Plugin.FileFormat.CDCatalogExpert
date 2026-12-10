using System;
using System.Collections.Generic;
using System.Globalization;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.Properties;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Import;

internal static class ZdcRecordProjection
{
    internal static CatalogRecord Read(Dictionary<string, object?> row)
    {
        var kind = Enum.Parse<CatalogRecordKind>((string)row["kind"]!, ignoreCase: true);
        var rawSize = row["sizeBytes"] as string;
        var properties = new Dictionary<string, object?>(
            row.GetValueOrDefault("properties") as IReadOnlyDictionary<string, object?>
            ?? new Dictionary<string, object?>(), StringComparer.Ordinal);
        var size = 0L;
        if (ulong.TryParse(rawSize, NumberStyles.None, CultureInfo.InvariantCulture, out var unsignedSize))
        {
            size = unsignedSize > long.MaxValue ? long.MaxValue : (long)unsignedSize;
            if (unsignedSize > long.MaxValue)
            {
                properties[KnownPropertyKeys.Size] = rawSize;
            }
        }

        return new CatalogRecord((string)row["nodeId"]!, (string)row["name"]!, kind)
        {
            ParentId = row["parentId"] as string,
            Size = size,
            Properties = properties
        };
    }

    internal static Dictionary<string, object?> Write(CatalogRecord record) =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["nodeId"] = record.Id,
            ["parentId"] = record.ParentId,
            ["kind"] = record.Kind.ToString().ToLowerInvariant(),
            ["name"] = record.Name,
            ["sizeBytes"] = WriteSize(record),
            ["properties"] = new Dictionary<string, object?>(record.Properties, StringComparer.Ordinal)
        };

    private static string WriteSize(CatalogRecord record)
    {
        if (record.Size == long.MaxValue &&
            record.Properties.TryGetValue(KnownPropertyKeys.Size, out var rawSize) &&
            ulong.TryParse(Convert.ToString(rawSize, CultureInfo.InvariantCulture), NumberStyles.None,
                CultureInfo.InvariantCulture, out var unsignedSize) && unsignedSize > long.MaxValue)
        {
            return unsignedSize.ToString(CultureInfo.InvariantCulture);
        }

        return record.Size.ToString(CultureInfo.InvariantCulture);
    }
}
