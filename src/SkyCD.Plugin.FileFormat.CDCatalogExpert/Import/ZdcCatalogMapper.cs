
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.SDK.Database.Catalog.Properties;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Export;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Models;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Parsing;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Import;

/// <summary>
/// Converts between parsed ZDC catalogs and SDK catalog records, and
/// between records and containers.
/// </summary>
/// <remarks>
/// <para>
/// Row shapes follow the repository convention: <c>nodeId</c>,
/// <c>parentId</c>, <c>kind</c> (<c>folder</c>/<c>media</c>/<c>file</c>),
/// <c>name</c>, <c>sizeBytes</c>, and a <c>properties</c> dictionary. Raw
/// legacy values travel as their original invariant text; unknown XML
/// attributes travel as JSON arrays; covers travel as Base64.
/// </para>
/// <para>
/// Writing regenerates disc GUIDs deterministically from the catalog and
/// disc identity, so repeated saves of unchanged rows are byte-identical
/// apart from values the host explicitly changes.
/// </para>
/// </remarks>
public static class ZdcCatalogMapper
{
    internal const string CatalogMetadataKey = "cdcatalogexpert.catalog";
    internal const string NodeKindKey = "ZdcNodeKind";
    internal const string CatalogNameKey = "ZdcCatalogName";
    internal const string CatalogDescriptionKey = "ZdcCatalogDescription";
    internal const string CatalogExtensionsKey = "ZdcCatalogExtensions";
    internal const string GroupTimestampKey = "ZdcGroupTimestamp";
    internal const string GroupExtensionsKey = "ZdcGroupExtensions";
    internal const string DiscGuidKey = "ZdcDiscGuid";
    internal const string SourcePathKey = "ZdcSourcePath";
    internal const string CreatedKey = "ZdcCreated";
    internal const string ModifiedKey = "ZdcModified";
    internal const string DescriptionKey = "ZdcDescription";
    internal const string VolumeLabelKey = "ZdcVolumeLabel";
    internal const string FileSystemKey = "ZdcFileSystem";
    internal const string MediaTypeKey = "ZdcMediaType";
    internal const string VolumeSerialKey = "ZdcVolumeSerial";
    internal const string CapacityKey = "ZdcCapacity";
    internal const string FreeSpaceKey = "ZdcFreeSpace";
    internal const string OptionsKey = "ZdcOptions";
    internal const string ScanFlagAKey = "ZdcScanFlagA";
    internal const string ScanFlagBKey = "ZdcScanFlagB";
    internal const string ScanFlagCKey = "ZdcScanFlagC";
    internal const string ScanFlagDKey = "ZdcScanFlagD";
    internal const string ScanFlagEKey = "ZdcScanFlagE";
    internal const string ScanFlagFKey = "ZdcScanFlagF";
    internal const string ScanFlagGKey = "ZdcScanFlagG";
    internal const string CoverMemberKey = "ZdcCoverMember";
    internal const string CoverKey = "ZdcCover";
    internal const string KeywordsKey = "ZdcKeywords";
    internal const string ItemLocationKey = "skycd.item_location";
    internal const string IndexCodeKey = "ZdcIndexCode";
    internal const string BarcodeKey = "ZdcBarcode";
    internal const string RatingKey = "ZdcRating";
    internal const string DiscExtensionsKey = "ZdcDiscExtensions";
    internal const string AttributesKey = "ZdcAttributes";
    internal const string TimestampBKey = "ZdcTimestampB";
    internal const string EntryExtensionsKey = "ZdcEntryExtensions";

    private const string SourceKey = "ZdcSource";
    private const string SourceValue = "cdcatalogexpert-native";
    private const string CscKey = "ZdcCsc";
    private const string OofKey = "ZdcOof";
    private const string ProfileKeyPrefix = "ZdcProfile";
    private const string ReservedProfileKey = "ZdcReservedProfile";

    internal static bool CanPreserveCatalogMetadata(string key, object? value)
    {
        if (key != CatalogMetadataKey) return false;
        return value switch
        {
            IReadOnlyDictionary<string, object?> fields => fields.Keys.All(IsCatalogMetadataField),
            JsonElement { ValueKind: JsonValueKind.Object } json =>
                json.EnumerateObject().All(property => IsCatalogMetadataField(property.Name)),
            _ => false
        };
    }

    private static bool IsCatalogMetadataField(string key) => key is NodeKindKey or SourceKey or CatalogNameKey
        or CatalogDescriptionKey or CatalogExtensionsKey or CscKey or OofKey or ReservedProfileKey
        || (key.StartsWith(ProfileKeyPrefix, StringComparison.Ordinal) && key.Length == ProfileKeyPrefix.Length + 1
            && key[^1] is >= 'A' and <= 'E');

    /// <summary>Builds the catalog record document for a parsed catalog.</summary>
    public static ZdcReportDocument BuildReport(ZdcCatalogReadResult readResult, ZdcDatabase database, string fileStem)
    {
        ArgumentNullException.ThrowIfNull(readResult);
        ArgumentNullException.ThrowIfNull(database);

        var catalog = readResult.Catalog;
        var rows = new List<CatalogItem>();
        var counts = new Counters();

        var catalogProperties = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            [NodeKindKey] = "catalog",
            [SourceKey] = SourceValue,
            [CatalogNameKey] = catalog.Name,
            [CscKey] = database.Csc.ToString(CultureInfo.InvariantCulture),
            [OofKey] = database.Oof.ToString(CultureInfo.InvariantCulture),
            [ReservedProfileKey] = Convert.ToBase64String(database.ReservedProfile)
        };
        for (var i = 0; i < database.ProfileValues.Length; i++)
        {
            catalogProperties[$"{ProfileKeyPrefix}{(char)('A' + i)}"] =
                database.ProfileValues[i].ToString(CultureInfo.InvariantCulture);
        }

        SetIfNotEmpty(catalogProperties, CatalogDescriptionKey, catalog.Description);
        SetExtensions(catalogProperties, CatalogExtensionsKey, catalog.ExtensionAttributes);

        AddIndexEntries(rows, catalog.Children, null, "g", counts);
        counts.Records = counts.Groups + counts.Discs + counts.Entries;

        var skippedReasons = new List<string>(readResult.Warnings);
        WalkDiscs(catalog.Children, disc =>
        {
            if (disc.StorageLocation is not null && string.IsNullOrWhiteSpace(disc.StorageLocation))
            {
                skippedReasons.Add($"Disc '{disc.Name}': blank storage location value was ignored.");
            }
        });

        var summary = new ZdcImportSummary(
            TotalRecordsRead: counts.Records,
            ImportedRecordsCount: counts.Records,
            SkippedRecordsCount: 0,
            IsPartialReport: false,
            SkippedReasons: skippedReasons,
            UnsupportedFields: CollectUnsupportedMembers(database).ToList(),
            DetectedVersion: "9.x");

        _ = fileStem;
        return new ZdcReportDocument(rows, summary) { CatalogMetadata = catalogProperties };
    }

    private static void AddIndexEntries(
        List<CatalogItem> rows,
        IReadOnlyList<ZdcCatalogEntry> entries,
        string? parentId,
        string indexPath,
        Counters counts)
    {
        for (var i = 0; i < entries.Count; i++)
        {
            var path = $"{indexPath}/{i}";
            switch (entries[i])
            {
                case ZdcGroup group:
                    {
                        var id = $"zdc:group/{path}";
                        var properties = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                        {
                            [NodeKindKey] = "group"
                        };
                        SetIfNotEmpty(properties, GroupTimestampKey, group.Timestamp);
                        SetExtensions(properties, GroupExtensionsKey, group.ExtensionAttributes);
                        rows.Add(CreateRecord(id, parentId, CatalogItemKind.Folder, group.Name, "0", properties));
                        counts.Groups++;
                        AddIndexEntries(rows, group.Children, id, path, counts);
                        break;
                    }

                case ZdcDisc disc:
                    {
                        var id = $"zdc:media/{path}";
                        rows.Add(CreateRecord(id, parentId, CatalogItemKind.Media, disc.Name, "0", BuildDiscProperties(disc)));
                        counts.Discs++;
                        AddTreeEntries(rows, disc.Tree.Entries, id, id, counts);
                        break;
                    }

                default:
                    throw new ZdcUnsupportedCatalogEntryException(entries[i].GetType().Name);
            }
        }
    }

    private static Dictionary<string, object?> BuildDiscProperties(ZdcDisc disc)
    {
        var properties = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            [NodeKindKey] = "disc",
            [DiscGuidKey] = disc.GuidText
        };

        SetIfNotEmpty(properties, SourcePathKey, disc.SourcePath);
        SetIfNotEmpty(properties, CreatedKey, disc.Created);
        SetIfNotEmpty(properties, ModifiedKey, disc.Modified);
        SetIfNotEmpty(properties, DescriptionKey, disc.Description);
        SetIfNotEmpty(properties, VolumeLabelKey, disc.VolumeLabel);
        SetIfNotEmpty(properties, FileSystemKey, disc.FileSystem);
        SetIfNotEmpty(properties, MediaTypeKey, disc.MediaType);
        SetIfNotEmpty(properties, VolumeSerialKey, disc.VolumeSerial);
        SetIfNotEmpty(properties, CapacityKey, disc.Capacity);
        SetIfNotEmpty(properties, FreeSpaceKey, disc.FreeSpace);
        SetIfNotEmpty(properties, OptionsKey, disc.Options);
        SetIfNotEmpty(properties, ScanFlagAKey, disc.ScanFlagA);
        SetIfNotEmpty(properties, ScanFlagBKey, disc.ScanFlagB);
        SetIfNotEmpty(properties, ScanFlagCKey, disc.ScanFlagC);
        SetIfNotEmpty(properties, ScanFlagDKey, disc.ScanFlagD);
        SetIfNotEmpty(properties, ScanFlagEKey, disc.ScanFlagE);
        SetIfNotEmpty(properties, ScanFlagFKey, disc.ScanFlagF);
        SetIfNotEmpty(properties, ScanFlagGKey, disc.ScanFlagG);
        SetIfNotEmpty(properties, CoverMemberKey, disc.CoverMemberName);
        SetIfNotEmpty(properties, KeywordsKey, disc.Keywords);
        if (!string.IsNullOrWhiteSpace(disc.StorageLocation))
        {
            properties[ItemLocationKey] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["name"] = disc.StorageLocation
            };
        }
        SetIfNotEmpty(properties, IndexCodeKey, disc.IndexCode);
        SetIfNotEmpty(properties, BarcodeKey, disc.Barcode);
        SetIfNotEmpty(properties, RatingKey, disc.Rating);
        if (disc.Cover is { Length: > 0 })
        {
            properties[CoverKey] = Convert.ToBase64String(disc.Cover);
        }

        SetExtensions(properties, DiscExtensionsKey, disc.ExtensionAttributes);
        return properties;
    }

    private static void AddTreeEntries(
        List<CatalogItem> rows,
        IReadOnlyList<ZdcTreeEntry> entries,
        string parentId,
        string pathBase,
        Counters counts)
    {
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var path = $"{pathBase}/{i}";
            var kind = entry.IsDirectory ? CatalogItemKind.Folder : CatalogItemKind.File;
            var id = $"zdc:tree/{path}";
            var size = entry.IsDirectory ? "0" : entry.Size ?? "0";
            rows.Add(CreateRecord(id, parentId, kind, entry.Name, size, BuildTreeProperties(entry)));
            counts.Entries++;
            if (entry.IsDirectory)
            {
                AddTreeEntries(rows, entry.Children, id, path, counts);
            }
        }
    }

    private static Dictionary<string, object?> BuildTreeProperties(ZdcTreeEntry entry)
    {
        var properties = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            [NodeKindKey] = entry.IsDirectory ? "directory" : "file"
        };
        SetIfNotEmpty(properties, AttributesKey, entry.Attributes);
        SetIfNotEmpty(properties, ModifiedKey, entry.Modified);
        SetIfNotEmpty(properties, CreatedKey, entry.Created);
        SetIfNotEmpty(properties, TimestampBKey, entry.TimestampB);
        SetIfNotEmpty(properties, DescriptionKey, entry.Description);
        SetIfNotEmpty(properties, KeywordsKey, entry.Keywords);
        SetExtensions(properties, EntryExtensionsKey, entry.ExtensionAttributes);
        return properties;
    }

    /// <summary>Rebuilds a container from the catalog records.</summary>
    public static ZdcDatabase ToDatabase(IReadOnlyList<CatalogItem> rows, string? fileStem,
        IReadOnlyDictionary<string, object?>? metadata = null)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var node = RowTree.Build(rows);
        IReadOnlyDictionary<string, object?>? catalogProperties = null;
        if (metadata?.TryGetValue(CatalogMetadataKey, out var rawMetadata) == true)
        {
            catalogProperties = rawMetadata switch
            {
                IReadOnlyDictionary<string, object?> values => values,
                JsonElement { ValueKind: JsonValueKind.Object } json =>
                    json.EnumerateObject().ToDictionary(static p => p.Name, static p => (object?)p.Value, StringComparer.OrdinalIgnoreCase),
                _ => catalogProperties
            };
        }

        var catalog = new ZdcCatalog();
        var children = node.Roots;
        if (catalogProperties is not null)
        {
            catalog.Name = ReadString(catalogProperties, CatalogNameKey) is { Length: > 0 } name
                ? name
                : (string.IsNullOrWhiteSpace(fileStem) ? "Catalog" : fileStem.Trim());
            catalog.Description = ReadString(catalogProperties, CatalogDescriptionKey) ?? string.Empty;
            ReadExtensions(catalogProperties, CatalogExtensionsKey, catalog.ExtensionAttributes);
        }
        else
        {
            catalog.Name = string.IsNullOrWhiteSpace(fileStem) ? "Catalog" : fileStem.Trim();
        }

        var writer = new IndexBuilder(catalog.Name);
        writer.AddEntries(children);
        catalog.Children.AddRange(writer.Entries);

        var database = new ZdcDatabase();
        if (catalogProperties is not null)
        {
            var properties = catalogProperties;
            database.Csc = ParseUInt32(properties, CscKey);
            database.Oof = ParseUInt32(properties, OofKey);
            for (var i = 0; i < database.ProfileValues.Length; i++)
            {
                database.ProfileValues[i] = ParseUInt32(properties, $"{ProfileKeyPrefix}{(char)('A' + i)}");
            }

            database.ReservedProfile = ParseBytes(properties, ReservedProfileKey, ZdcFormat.ReservedProfileSize);
        }

        AddMembers(database, catalog);
        return database;
    }

    private static void AddMembers(ZdcDatabase database, ZdcCatalog catalog)
    {
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ZdcFormat.IndexMemberName
        };
        var discIndex = 0;
        WalkDiscs(catalog.Children, disc =>
        {
            var guidText = NormalizeGuid(disc.GuidText, catalog.Name, disc.Name, discIndex);
            while (!usedNames.Add($"{guidText}.xml"))
            {
                guidText = NormalizeGuid(null, catalog.Name, disc.Name, discIndex + usedNames.Count);
            }

            discIndex++;
            disc.GuidText = guidText;
            database.Members.Add(new ZdcMember
            {
                FileName = $"{guidText}.xml",
                Payload = ZdcCatalogXmlWriter.WriteDiscTree(disc.Tree)
            });

            if (disc.Cover is { Length: > 0 })
            {
                var coverName = string.IsNullOrWhiteSpace(disc.CoverMemberName)
                    ? $"{guidText}.jpg"
                    : disc.CoverMemberName;
                if (!usedNames.Add(coverName))
                {
                    coverName = $"{guidText}.jpg";
                    usedNames.Add(coverName);
                }

                disc.CoverMemberName = coverName;
                database.Members.Add(new ZdcMember
                {
                    FileName = coverName,
                    Payload = disc.Cover
                });
            }
        });

        database.Members.Insert(0, new ZdcMember
        {
            FileName = ZdcFormat.IndexMemberName,
            Payload = ZdcCatalogXmlWriter.WriteIndex(catalog)
        });
    }

    internal static string NormalizeGuid(string? guidText, string catalogName, string discName, int index)
    {
        var trimmed = guidText?.Trim() ?? string.Empty;
        var bare = trimmed.StartsWith('{') && trimmed.EndsWith('}') ? trimmed[1..^1] : trimmed;
        if (Guid.TryParse(bare, out var parsed))
        {
            return $"{{{parsed:D}}}";
        }

        var seed = Encoding.UTF8.GetBytes(
            $"{catalogName}\u001F{discName}\u001F{index.ToString(CultureInfo.InvariantCulture)}");
        var hash = SHA256.HashData(seed);
        var generated = new Guid(hash.AsSpan(0, 16));
        return $"{{{generated:D}}}";
    }

    private static IEnumerable<string> CollectUnsupportedMembers(ZdcDatabase database)
    {
        var unsupported = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var member in database.Members)
        {
            if (member.FileType != 0)
            {
                unsupported.Add($"FileType=0x{member.FileType:X8}");
            }

            if (member.EntryType != 0)
            {
                unsupported.Add($"EntryType=0x{member.EntryType:X8}");
            }
        }

        return unsupported;
    }

    private static CatalogItem CreateRecord(
        string nodeId,
        string? parentId,
        CatalogItemKind kind,
        string name,
        string sizeBytes,
        Dictionary<string, object?> properties)
    {
        var size = 0L;
        if (ulong.TryParse(sizeBytes, NumberStyles.None, CultureInfo.InvariantCulture, out var unsignedSize))
        {
            size = unsignedSize > long.MaxValue ? long.MaxValue : (long)unsignedSize;
            if (unsignedSize > long.MaxValue)
            {
                properties[KnownPropertyKeys.Size] = sizeBytes;
            }
        }

        return new CatalogItem(nodeId, name, kind)
        {
            ParentId = parentId,
            Size = size,
            Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection(properties)
        };
    }

    private static void SetIfNotEmpty(Dictionary<string, object?> properties, string key, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            properties[key] = value;
        }
    }

    private static void SetExtensions(
        Dictionary<string, object?> properties,
        string key,
        List<KeyValuePair<string, string>> extensions)
    {
        if (extensions.Count > 0)
        {
            properties[key] = JsonSerializer.Serialize(extensions);
        }
    }

    private static void ReadExtensions(
        IReadOnlyDictionary<string, object?> properties,
        string key,
        List<KeyValuePair<string, string>> target)
    {
        var json = ReadString(properties, key);
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }

        try
        {
            var parsed = JsonSerializer.Deserialize<List<KeyValuePair<string, string>>>(json);
            if (parsed is not null)
            {
                target.AddRange(parsed);
            }
        }
        catch (JsonException)
        {
            // Leniency on the write path: unreadable extension data is dropped.
        }
    }

    private static uint ParseUInt32(IReadOnlyDictionary<string, object?> properties, string key) =>
        uint.TryParse(ReadString(properties, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : 0;

    private static byte[] ParseBytes(
        IReadOnlyDictionary<string, object?> properties,
        string key,
        int expectedLength)
    {
        var text = ReadString(properties, key);
        if (!string.IsNullOrEmpty(text))
        {
            try
            {
                var raw = Convert.FromBase64String(text);
                if (raw.Length == expectedLength || expectedLength == 0)
                {
                    return raw;
                }
            }
            catch (FormatException)
            {
                // Leniency on the write path: unreadable preserved values are dropped.
            }
        }

        return new byte[expectedLength];
    }

    internal static string? ReadString(IReadOnlyDictionary<string, object?> properties, string key) =>
        properties.TryGetValue(key, out var value) ? value?.ToString() : null;

    private static void WalkDiscs(IEnumerable<ZdcCatalogEntry> entries, Action<ZdcDisc> visit)
    {
        foreach (var entry in entries)
        {
            switch (entry)
            {
                case ZdcGroup group:
                    WalkDiscs(group.Children, visit);
                    break;
                case ZdcDisc disc:
                    visit(disc);
                    break;
                default:
                    throw new ZdcUnsupportedCatalogEntryException(entry.GetType().Name);
            }
        }
    }

    private sealed class Counters
    {
        public int Groups;
        public int Discs;
        public int Entries;
        public int Records;
    }

    private sealed class RowTree
    {
        private readonly Dictionary<string, RowTree> byId = new(StringComparer.Ordinal);

        private RowTree(CatalogItem row, string id)
        {
            Row = row;
            Id = id;
        }

        public CatalogItem Row { get; }

        public string Id { get; }

        public string Name => Row.Name;

        public IReadOnlyDictionary<string, object?> Properties => Row.Properties;

        public List<RowTree> Children { get; } = [];

        public List<RowTree> Roots { get; } = [];

        public static RowTree Build(IReadOnlyList<CatalogItem> rows)
        {
            var root = new RowTree(new CatalogItem("<root>", string.Empty, CatalogItemKind.Folder), "<root>");
            var all = new List<RowTree>(rows.Count);
            foreach (var row in rows)
            {
                var id = row.Id;
                if (string.IsNullOrWhiteSpace(id))
                {
                    id = $"row:{all.Count}";
                }

                if (root.byId.ContainsKey(id))
                {
                    id = $"{id}#{all.Count}";
                }

                var node = new RowTree(row, id);
                root.byId[id] = node;
                all.Add(node);
            }

            foreach (var node in all)
            {
                var parentId = node.Row.ParentId;
                if (string.IsNullOrWhiteSpace(parentId) ||
                    parentId.Equals("-1", StringComparison.Ordinal) ||
                    !root.byId.TryGetValue(parentId, out var parent))
                {
                    root.Roots.Add(node);
                    continue;
                }

                parent.Children.Add(node);
            }

            // Break parent cycles: any node that never reaches a root is promoted.
            var reachable = new HashSet<RowTree>();
            var stack = new Stack<RowTree>(root.Roots);
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (!reachable.Add(current))
                {
                    continue;
                }

                foreach (var child in current.Children)
                {
                    stack.Push(child);
                }
            }

            foreach (var node in all)
            {
                if (!reachable.Contains(node))
                {
                    root.Roots.Add(node);
                }
            }

            return root;
        }
    }

    private sealed class IndexBuilder(string catalogName)
    {
        public List<ZdcCatalogEntry> Entries { get; } = [];

        public void AddEntries(IReadOnlyList<RowTree> rows)
        {
            foreach (var row in rows)
            {
                var kind = row.Row.Kind;
                if (kind == CatalogItemKind.Media)
                {
                    Entries.Add(BuildDisc(row, catalogName));
                    continue;
                }

                if (kind == CatalogItemKind.Folder)
                {
                    Entries.Add(BuildGroup(row));
                    continue;
                }

                throw new ZdcEntryRequiresDiscException(row.Name);
            }
        }

        private ZdcGroup BuildGroup(RowTree row)
        {
            var group = new ZdcGroup
            {
                Name = row.Name,
                Timestamp = ReadString(row.Properties, GroupTimestampKey)
            };
            ReadExtensions(row.Properties, GroupExtensionsKey, group.ExtensionAttributes);
            var builder = new IndexBuilder(catalogName);
            builder.AddEntries(row.Children);
            group.Children.AddRange(builder.Entries);
            return group;
        }

    }

    private static ZdcDisc BuildDisc(RowTree row, string catalogName)
    {
        var disc = new ZdcDisc { Name = row.Name };
        ReadDiscProperties(disc, row.Properties);
        foreach (var child in row.Children)
        {
            disc.Tree.Entries.Add(IndexBuilderToTreeEntry(child));
        }

        _ = catalogName;
        return disc;
    }

    private static void ReadDiscProperties(
        ZdcDisc disc,
        IReadOnlyDictionary<string, object?> properties)
    {
        disc.GuidText = ReadString(properties, DiscGuidKey) ?? string.Empty;
        disc.SourcePath = ReadString(properties, SourcePathKey);
        disc.Created = ReadString(properties, CreatedKey);
        disc.Modified = ReadString(properties, ModifiedKey);
        disc.Description = ReadString(properties, DescriptionKey);
        disc.VolumeLabel = ReadString(properties, VolumeLabelKey);
        disc.FileSystem = ReadString(properties, FileSystemKey);
        disc.MediaType = ReadString(properties, MediaTypeKey);
        disc.VolumeSerial = ReadString(properties, VolumeSerialKey);
        disc.Capacity = ReadString(properties, CapacityKey);
        disc.FreeSpace = ReadString(properties, FreeSpaceKey);
        disc.Options = ReadString(properties, OptionsKey);
        disc.ScanFlagA = ReadString(properties, ScanFlagAKey);
        disc.ScanFlagB = ReadString(properties, ScanFlagBKey);
        disc.ScanFlagC = ReadString(properties, ScanFlagCKey);
        disc.ScanFlagD = ReadString(properties, ScanFlagDKey);
        disc.ScanFlagE = ReadString(properties, ScanFlagEKey);
        disc.ScanFlagF = ReadString(properties, ScanFlagFKey);
        disc.ScanFlagG = ReadString(properties, ScanFlagGKey);
        disc.CoverMemberName = ReadString(properties, CoverMemberKey);
        disc.Keywords = ReadString(properties, KeywordsKey);
        disc.StorageLocation = ReadLocationName(properties.GetValueOrDefault(ItemLocationKey));
        disc.IndexCode = ReadString(properties, IndexCodeKey);
        disc.Barcode = ReadString(properties, BarcodeKey);
        disc.Rating = ReadString(properties, RatingKey);
        ReadExtensions(properties, DiscExtensionsKey, disc.ExtensionAttributes);
        var cover = ReadString(properties, CoverKey);
        if (!string.IsNullOrEmpty(cover))
        {
            try
            {
                disc.Cover = Convert.FromBase64String(cover);
            }
            catch (FormatException)
            {
                disc.Cover = null;
            }
        }
    }

    private static string? ReadLocationName(object? value)
    {
        switch (value)
        {
            case JsonElement { ValueKind: JsonValueKind.Object } element:
                foreach (var property in element.EnumerateObject())
                {
                    if (string.Equals(property.Name, "name", StringComparison.OrdinalIgnoreCase) &&
                        property.Value.ValueKind == JsonValueKind.String)
                    {
                        return property.Value.GetString();
                    }
                }

                return null;
            case IReadOnlyDictionary<string, object?> readOnly:
                foreach (var pair in readOnly)
                {
                    if (string.Equals(pair.Key, "name", StringComparison.OrdinalIgnoreCase))
                    {
                        return ReadLocationString(pair.Value);
                    }
                }

                return null;
            case System.Collections.IDictionary dictionary:
                foreach (System.Collections.DictionaryEntry pair in dictionary)
                {
                    if (string.Equals(pair.Key?.ToString(), "name", StringComparison.OrdinalIgnoreCase))
                    {
                        return ReadLocationString(pair.Value);
                    }
                }

                return null;
            default:
                return null;
        }
    }

    private static string? ReadLocationString(object? value) => value switch
    {
        string text => text,
        JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
        _ => null
    };

    private static ZdcTreeEntry IndexBuilderToTreeEntry(RowTree row)
    {
        var isDirectory = row.Row.Kind != CatalogItemKind.File;
        var entry = new ZdcTreeEntry
        {
            IsDirectory = isDirectory,
            Name = row.Name,
            Attributes = ReadString(row.Properties, AttributesKey),
            Modified = ReadString(row.Properties, ModifiedKey),
            Created = ReadString(row.Properties, CreatedKey),
            TimestampB = ReadString(row.Properties, TimestampBKey),
            Description = ReadString(row.Properties, DescriptionKey),
            Keywords = ReadString(row.Properties, KeywordsKey),
            Size = isDirectory ? null : ReadSize(row.Row)
        };
        ReadExtensions(row.Properties, EntryExtensionsKey, entry.ExtensionAttributes);
        foreach (var child in row.Children)
        {
            entry.Children.Add(IndexBuilderToTreeEntry(child));
        }

        return entry;
    }

    internal static string ReadSize(CatalogItem record)
    {
        if (record.Size == long.MaxValue &&
            record.Properties.TryGetValue(KnownPropertyKeys.Size, out var rawSize) &&
            ulong.TryParse(Convert.ToString(rawSize, CultureInfo.InvariantCulture), NumberStyles.None,
                CultureInfo.InvariantCulture, out var unsignedSize) && unsignedSize > long.MaxValue)
        {
            return unsignedSize.ToString(CultureInfo.InvariantCulture);
        }

        return Math.Max(0, record.Size).ToString(CultureInfo.InvariantCulture);
    }
}
