using SkyCD.SDK.FileFormats.DataLoss;
using SkyCD.Testing;
using SkyCD.SDK.Database.Catalog.Items;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Xunit;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Export;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Models;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Parsing;


namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests;

public sealed class ZdcWriterTests
{
    private readonly ZdcPlugin plugin = new();

    [Fact]
    public void OrderMembers_SortsIndexDiscsThenCovers()
    {
        var database = new ZdcDatabase();
        database.Members.Add(ZdcFixture.CoverMember(ZdcFixture.DiscGuidB, ZdcFixture.MinimalJpeg()));
        database.Members.Add(ZdcFixture.DiscMember(ZdcFixture.DiscGuidB, ZdcFixture.DiscXml(ZdcFixture.DiscGuidB)));
        database.Members.Add(ZdcFixture.DiscMember(ZdcFixture.DiscGuidA, ZdcFixture.DiscXml(ZdcFixture.DiscGuidA)));
        database.Members.Add(ZdcFixture.IndexMember(ZdcFixture.IndexXml(ZdcFixture.DiscGuidA)));

        var ordered = ZdcWriter.OrderMembers(database.Members).Select(m => m.FileName).ToList();
        Assert.Equal(
            [ZdcFormat.IndexMemberName, $"{ZdcFixture.DiscGuidA}.xml", $"{ZdcFixture.DiscGuidB}.xml", $"{ZdcFixture.DiscGuidB}.jpg"],
            ordered);
    }

    [Fact]
    public void Write_MissingIndex_SynthesizesEmptyIndex()
    {
        var database = new ZdcDatabase();
        database.Members.Add(ZdcFixture.DiscMember(ZdcFixture.DiscGuidA, ZdcFixture.DiscXml(ZdcFixture.DiscGuidA)));

        using var stream = ZdcFixture.StreamOf(ZdcFixture.Serialize(database));
        var restored = ZdcReader.Read(stream);
        Assert.Equal(2, restored.Members.Count);
        var index = Assert.Single(restored.Members, m => m.FileName == ZdcFormat.IndexMemberName);
        Assert.Empty(index.Payload);
    }

    [Fact]
    public void Write_NameTooLong_Throws()
    {
        var database = new ZdcDatabase();
        database.Members.Add(new ZdcMember { FileName = new string('a', 284) + ".xml", Payload = "<a/>"u8.ToArray() });
        Assert.ThrowsAny<SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions.ZdcCorruptException>(() => ZdcFixture.Serialize(database));
    }

    [Fact]
    public void Write_NonAsciiName_Throws()
    {
        var database = new ZdcDatabase();
        database.Members.Add(new ZdcMember { FileName = "crème.xml", Payload = "<a/>"u8.ToArray() });
        Assert.ThrowsAny<SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions.ZdcCorruptException>(() => ZdcFixture.Serialize(database));
    }

    [Fact]
    public void Write_EmptyName_Throws()
    {
        var database = new ZdcDatabase();
        database.Members.Add(new ZdcMember { FileName = string.Empty, Payload = "<a/>"u8.ToArray() });
        Assert.ThrowsAny<SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions.ZdcCorruptException>(() => ZdcFixture.Serialize(database));
    }

    [Fact]
    public async Task WriteAsync_FreshRows_WritesNeutralDefaultsAndReadsBack()
    {
        var rows = new List<CatalogItem>
        {
            new("media:fresh", "fresh", CatalogItemKind.Media),
            new("file:fresh/disc.xml", "disc.xml", CatalogItemKind.File) { ParentId = "media:fresh" }
        };

        using var target = new MemoryStream();
        await ZdcFixture.WriteReportAsync(plugin, target, rows);

        target.Position = 0;
        var restored = ZdcReader.Read(target);
        Assert.Contains(restored.Members, m => m.FileName == ZdcFormat.IndexMemberName);
        var discMember = Assert.Single(restored.Members, m =>
            m.FileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) &&
            m.FileName != ZdcFormat.IndexMemberName);
        Assert.Contains("disc.xml", Encoding.ASCII.GetString(discMember.Payload));
    }

    [Fact]
    public async Task WriteAsync_RootFileIsRejectedWithoutInventingADisc()
    {
        using var target = new MemoryStream();
        CatalogItem[] rows = [new("file", "root.txt", CatalogItemKind.File)];
        await Assert.ThrowsAsync<ZdcEntryRequiresDiscException>(() => ZdcFixture.WriteReportAsync(plugin, target, rows));
        Assert.Equal(0, target.Length);
    }

    [Fact]
    public async Task WriteAsync_EmptyRootFolderRemainsAFolder()
    {
        using var target = new MemoryStream();
        CatalogItem[] rows = [new("folder", "Library", CatalogItemKind.Folder)];
        await ZdcFixture.WriteReportAsync(plugin, target, rows);
        target.Position = 0;
        var restored = await ZdcFixture.ReadReportAsync(plugin, target);
        var folder = Assert.Single(restored.Records);
        Assert.Equal("Library", folder.Name);
        Assert.Equal(CatalogItemKind.Folder, folder.Kind);
        Assert.Null(folder.ParentId);
    }

    [Fact]
    public async Task RoundTrip_PluginReadWrite_PreservesHierarchyAndMetadata()
    {
        using var source = ZdcFixture.StreamOf(ZdcFixture.Serialize(ZdcFixture.SampleDatabase()));
        var document = await ZdcFixture.ReadReportAsync(plugin, source);

        using var target = new MemoryStream();
        await ZdcFixture.WriteReportAsync(plugin, target, document, "catalog.zdc");

        target.Position = 0;
        var redocument = await ZdcFixture.ReadReportAsync(plugin, target);
        Assert.Equal(document.Records.Count, redocument.Records.Count);
        for (var i = 0; i < document.Records.Count; i++)
        {
            Assert.Equal(document.Records[i].Id, redocument.Records[i].Id);
            Assert.Equal(document.Records[i].ParentId, redocument.Records[i].ParentId);
            Assert.Equal(document.Records[i].Kind, redocument.Records[i].Kind);
            Assert.Equal(document.Records[i].Name, redocument.Records[i].Name);
            Assert.Equal(document.Records[i].Size, redocument.Records[i].Size);
            Assert.Equal(
                Properties(document.Records[i]),
                Properties(redocument.Records[i]));
        }
    }

    [Fact]
    public async Task AssessmentCountsUnrepresentableCatalogMetadata()
    {
        using var catalog = new InMemoryCatalogRepository();
        catalog.Properties["cdcatalogexpert.catalog"] = new Dictionary<string, object?> { ["ZdcCatalogName"] = "Native title" };
        catalog.Properties["external"] = "Lost value";
        var loss = await plugin.AssessDataLossAsync("catalog.zdc", catalog);
        Assert.Equal(1, loss[FileFormatDataLossCategories.CatalogMetadata]);
        catalog.Properties["cdcatalogexpert.catalog"] = new Dictionary<string, object?> { ["unknown"] = "Unrepresentable native field" };
        loss = await plugin.AssessDataLossAsync("catalog.zdc", catalog);
        Assert.Equal(2, loss[FileFormatDataLossCategories.CatalogMetadata]);
    }

    [Fact]
    public async Task RoundTrip_SerializedCatalogMetadata_PreservesCatalogAndRootItems()
    {
        using var source = ZdcFixture.StreamOf(ZdcFixture.Serialize(ZdcFixture.SampleDatabase()));
        var document = await ZdcFixture.ReadReportAsync(plugin, source);
        using var target = new MemoryStream();
        await ZdcFixture.WriteReportAsync(plugin, target, document, serializeMetadata: true);
        target.Position = 0;
        var restored = await ZdcFixture.ReadReportAsync(plugin, target);

        Assert.Equal(document.CatalogMetadata, restored.CatalogMetadata);
        Assert.Equal(document.Records.Select(r => (r.Name, r.ParentId)),
            restored.Records.Select(r => (r.Name, r.ParentId)));
        Assert.DoesNotContain(restored.Records, r => r.Name == "Sample Catalog");
    }

    [Fact]
    public async Task WriteAsync_SameRowsTwice_IsByteIdentical()
    {
        using var source = ZdcFixture.StreamOf(ZdcFixture.Serialize(ZdcFixture.SampleDatabase()));
        var document = await ZdcFixture.ReadReportAsync(plugin, source);

        using var first = new MemoryStream();
        using var second = new MemoryStream();
        await ZdcFixture.WriteReportAsync(plugin, first, document);
        await ZdcFixture.WriteReportAsync(plugin, second, document);
        Assert.Equal(first.ToArray(), second.ToArray());
    }

    [Fact]
    public async Task WriteAsync_NonRepresentableCharacter_ReturnsFailure()
    {
        var rows = new List<CatalogItem>
        {
            new("media:1", "Disc \u4E2D", CatalogItemKind.Media)
        };

        using var target = new MemoryStream();
        var error = await Assert.ThrowsAnyAsync<Exception>(() => ZdcFixture.WriteReportAsync(plugin, target, rows));
        Assert.Contains("Windows-1252", error.Message);
    }

    private static IReadOnlyDictionary<string, object?> Properties(CatalogItem row) =>
        row.Properties;

    [Fact]
    public async Task WriteAsync_RefusesToOverwriteAnExistingFile()
    {
        var path = Path.GetTempFileName();
        try
        {
            await Assert.ThrowsAnyAsync<IOException>(() => plugin.WriteAsync(path,
                new InMemoryCatalogRepository()));
            Assert.Empty(await File.ReadAllBytesAsync(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
