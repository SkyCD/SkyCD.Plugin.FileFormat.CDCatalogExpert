using System.Collections;
using SkyCD.SDK.Models;
using System.Collections.Generic;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Models;

public sealed record ZdcReportDocument(IReadOnlyList<CatalogItem> Records, ZdcImportSummary Summary)
    : IReadOnlyList<CatalogItem>
{
    public IReadOnlyDictionary<string, object?> CatalogMetadata { get; init; } = new Dictionary<string, object?>();

    public int Count => Records.Count;

    public CatalogItem this[int index] => Records[index];

    public IEnumerator<CatalogItem> GetEnumerator() => Records.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
