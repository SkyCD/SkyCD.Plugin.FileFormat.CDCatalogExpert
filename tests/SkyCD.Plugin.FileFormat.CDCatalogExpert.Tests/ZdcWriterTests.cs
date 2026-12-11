using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using Xunit;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Export;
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
        var rows = new List<Dictionary<string, object?>>
        {
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["nodeId"] = "media:fresh",
                ["parentId"] = null,
                ["kind"] = "media",
                ["name"] = "fresh",
                ["sizeBytes"] = "0"
            },
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["nodeId"] = "file:fresh/disc.xml",
                ["parentId"] = "media:fresh",
                ["kind"] = "file",
                ["name"] = "disc.xml",
                ["sizeBytes"] = "0"
            }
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
    public async Task RoundTrip_PluginReadWrite_PreservesHierarchyAndMetadata()
    {
        using var source = ZdcFixture.StreamOf(ZdcFixture.Serialize(ZdcFixture.SampleDatabase()));
        var document = await ZdcFixture.ReadReportAsync(plugin, source);

        using var target = new MemoryStream();
        await ZdcFixture.WriteReportAsync(plugin, target, document, "catalog.zdc");

        target.Position = 0;
        var redocument = await ZdcFixture.ReadReportAsync(plugin, target);
        Assert.Equal(document.Rows.Count, redocument.Rows.Count);
        for (var i = 0; i < document.Rows.Count; i++)
        {
            Assert.Equal(document.Rows[i]["nodeId"], redocument.Rows[i]["nodeId"]);
            Assert.Equal(document.Rows[i]["parentId"], redocument.Rows[i]["parentId"]);
            Assert.Equal(document.Rows[i]["kind"], redocument.Rows[i]["kind"]);
            Assert.Equal(document.Rows[i]["name"], redocument.Rows[i]["name"]);
            Assert.Equal(document.Rows[i]["sizeBytes"], redocument.Rows[i]["sizeBytes"]);
            Assert.Equal(
                Properties(document.Rows[i]),
                Properties(redocument.Rows[i]));
        }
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
        var rows = new List<Dictionary<string, object?>>
        {
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["nodeId"] = "media:1",
                ["parentId"] = null,
                ["kind"] = "media",
                ["name"] = "Disc \u4E2D",
                ["sizeBytes"] = "0"
            }
        };

        using var target = new MemoryStream();
        var error = await Assert.ThrowsAnyAsync<Exception>(() => ZdcFixture.WriteReportAsync(plugin, target, rows));
        Assert.Contains("Windows-1252", error.Message);
    }

    private static Dictionary<string, object?> Properties(Dictionary<string, object?> row) =>
        Assert.IsType<Dictionary<string, object?>>(row["properties"]);

    [Fact]
    public async Task WriteAsync_RefusesToOverwriteAnExistingFile()
    {
        var path = Path.GetTempFileName();
        try
        {
            await Assert.ThrowsAnyAsync<IOException>(() => plugin.WriteAsync(path,
                AsyncEnumerable.Empty<SkyCD.SDK.Capabilities.Catalog.CatalogRecord>()));
            Assert.Empty(await File.ReadAllBytesAsync(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
