using System.Collections;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Models;

public sealed record ZdcReportDocument(IReadOnlyList<CatalogRecord> Records, ZdcImportSummary Summary)
    : IReadOnlyList<CatalogRecord>
{
    public IReadOnlyDictionary<string, object?> CatalogMetadata { get; init; } = new Dictionary<string, object?>();

    public int Count => Records.Count;

    public CatalogRecord this[int index] => Records[index];

    public IEnumerator<CatalogRecord> GetEnumerator() => Records.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
