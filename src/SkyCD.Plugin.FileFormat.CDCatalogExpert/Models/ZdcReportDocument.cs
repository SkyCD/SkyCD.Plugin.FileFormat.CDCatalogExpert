using System.Collections;
using SkyCD.SDK.Database.Catalog.Items;
using System.Collections.Generic;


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
