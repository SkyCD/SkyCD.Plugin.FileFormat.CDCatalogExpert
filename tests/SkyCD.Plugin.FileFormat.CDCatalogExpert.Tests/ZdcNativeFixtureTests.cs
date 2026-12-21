using System;
using SkyCD.SDK.Database.Catalog.Items;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Import;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Models;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Parsing;

using SkyCD.SDK.Database.Catalog.Properties;
using Xunit;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests;

public sealed class ZdcNativeFixtureTests
{
    private static string FixturePath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "skycd.zdc");

    [Fact]
    public void Read_NativeFixture_ReassemblesEveryMemberAndIgnoresUnusedDirectoryPointer()
    {
        using var source = File.OpenRead(FixturePath);
        Assert.Equal(168216, source.Length);
        Assert.Equal(41, ReadInt32At(source, 328));

        var directoryChunk = ReadInt32At(source, 320);
        var nextDirectoryChunk = ReadInt32At(source, 280 + directoryChunk * 4096);
        Assert.True(nextDirectoryChunk >= 41);

        source.Position = 0;
        var database = ZdcReader.Read(source);
        Assert.Collection(database.Members,
            member => AssertMember(member, "zdc_index.xml", 1, 862,
                "E860C246DBC3ADA6E50F8F5F496E1D481C46F812179272F7346A2C466EE4AB31"),
            member => AssertMember(member, "{D76EF9FA-57B0-4493-8D3E-5ACE2D721424}.xml", 24, 459924,
                "91A6BCAE6828607A17E8123D317E5EC60A1EC3EFC6B3145E71893D8E9B4FF9A7"),
            member => AssertMember(member, "{D2A97453-12AC-4B58-9B48-164DC6591073}.xml", 3, 42245,
                "AF2C2D76D2D2E24411B53CDB16C8B36C4A8EBAACE61AFE783770493A0B5051D1"));
    }

    [Fact]
    public void Read_NativeFixtureWithInvalidProfileMagic_RejectsContainer()
    {
        var bytes = File.ReadAllBytes(FixturePath);
        Assert.True(bytes.AsSpan(280, 8).SequenceEqual("AASFSSGN"u8));
        bytes[280] = 0;

        using var source = ZdcFixture.StreamOf(bytes);
        Assert.Throws<ZdcInvalidProfileSignatureException>(() => ZdcReader.Read(source));
    }

    [Fact]
    public async Task ReadAsync_NativeFixture_ImportsBothCompleteDiscTrees()
    {
        using var source = File.OpenRead(FixturePath);
        var document = await ZdcFixture.ReadReportAsync(new ZdcPlugin(), source, "skycd.zdc");

        var (wholeDisc, audioDisc) = AssertHierarchy(document.Records, 4861, 159, 450, 12);
        Assert.Equal(@"C:\skycd-source", wholeDisc.Properties[ZdcCatalogMapper.SourcePathKey]);
        Assert.Equal("SkyCD plugin fixture - 4861 files and 159 folders generated 2026-12-11",
            wholeDisc.Properties[ZdcCatalogMapper.DescriptionKey]);
        Assert.Equal(@"C:\skycd-source\Audio", audioDisc.Properties[ZdcCatalogMapper.SourcePathKey]);
        Assert.Equal("Second disc: Audio subtree only", audioDisc.Properties[ZdcCatalogMapper.DescriptionKey]);
        Assert.Equal("fixture, skycd, plugin-test", audioDisc.Properties[ZdcCatalogMapper.KeywordsKey]);

        var directory = Assert.Single(document.Records,
            record => record.Name == "3D" && record.ParentId == wholeDisc.Id);
        Assert.Equal("16", directory.Properties[ZdcCatalogMapper.AttributesKey]);
        Assert.Equal("1569405131", directory.Properties[ZdcCatalogMapper.ModifiedKey]);
        Assert.Equal("1569405131", directory.Properties[ZdcCatalogMapper.CreatedKey]);
        Assert.Equal("1569412021", directory.Properties[ZdcCatalogMapper.TimestampBKey]);

        var audioDirectory = Assert.Single(document.Records,
            record => record.Name == "alpha_008" && record.ParentId == audioDisc.Id);
        var audioFile = Assert.Single(document.Records,
            record => record.Name == "alpha_audio_0322.wav" && record.ParentId == audioDirectory.Id);
        Assert.Equal(CatalogItemKind.File, audioFile.Kind);
        Assert.Equal("114177", ZdcCatalogMapper.ReadSize(audioFile));
        Assert.Equal("32", audioFile.Properties[ZdcCatalogMapper.AttributesKey]);
        Assert.Equal("1560229738", audioFile.Properties[ZdcCatalogMapper.ModifiedKey]);
        Assert.Equal("1559836522", audioFile.Properties[ZdcCatalogMapper.CreatedKey]);
        Assert.Equal("1569412513", audioFile.Properties[ZdcCatalogMapper.TimestampBKey]);
    }

    [Fact]
    public async Task WriteAsync_SimilarCatalog_WritesGroupedDiscsAndMultiChunkTrees()
    {
        var rows = new List<CatalogItem>
        {
            new("group", "SkyCD Fixtures", CatalogItemKind.Folder)
            {
                Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection { [ZdcCatalogMapper.NodeKindKey] = "group" }
            },
            NewDisc("whole", null, "_skycd-source", "Shelf A1", "SKY-001", "2354770001"),
            NewDisc("audio", "group", "_Audio", "Drawer B2", "SKY-002", "2354770002")
        };
        AddDiscTree(rows, "whole", 4861, 159);
        AddDiscTree(rows, "audio", 450, 12);

        var plugin = new ZdcPlugin();
        using var target = new MemoryStream();
        await ZdcFixture.WriteReportAsync(plugin, target, rows, "recreated.zdc");
        target.Position = 0;
        var database = ZdcReader.Read(target);
        Assert.Equal(3, database.Members.Count);
        Assert.Single(database.Members, member => member.FileName == ZdcFormat.IndexMemberName);
        Assert.All(database.Members.Where(member => member.FileName != ZdcFormat.IndexMemberName),
            member => Assert.True(member.DataHeaders.Count > 1));

        target.Position = 0;
        var document = await ZdcFixture.ReadReportAsync(plugin, target, "recreated.zdc");
        AssertHierarchy(document.Records, 4861, 159, 450, 12);
        var directory = Assert.Single(document.Records, record => record.Name == "audio-11");
        var file = Assert.Single(document.Records,
            record => record.Name == FileName(443) && record.ParentId == directory.Id);
        Assert.Equal("543", ZdcCatalogMapper.ReadSize(file));
        Assert.Equal("32", file.Properties[ZdcCatalogMapper.AttributesKey]);
    }

    private static (CatalogItem WholeDisc, CatalogItem AudioDisc) AssertHierarchy(
        IReadOnlyList<CatalogItem> records, int wholeFiles, int wholeFolders, int audioFiles, int audioFolders)
    {
        var group = Assert.Single(records, record => NodeKind(record) == "group");
        Assert.Equal("SkyCD Fixtures", group.Name);
        Assert.Null(group.ParentId);

        var discs = records.Where(record => record.Kind == CatalogItemKind.Media).ToList();
        Assert.Equal(2, discs.Count);
        var wholeDisc = Assert.Single(discs, record => record.Name == "_skycd-source");
        var audioDisc = Assert.Single(discs, record => record.Name == "_Audio");
        Assert.Null(wholeDisc.ParentId);
        Assert.Equal(group.Id, audioDisc.ParentId);
        AssertDiscMetadata(wholeDisc, "Shelf A1", "SKY-001", "2354770001");
        AssertDiscMetadata(audioDisc, "Drawer B2", "SKY-002", "2354770002");

        var childrenByParent = records.ToLookup(record => record.ParentId);
        var wholeTree = Descendants(wholeDisc.Id, childrenByParent).ToList();
        var audioTree = Descendants(audioDisc.Id, childrenByParent).ToList();
        Assert.Equal(wholeFiles, wholeTree.Count(record => record.Kind == CatalogItemKind.File));
        Assert.Equal(wholeFolders, wholeTree.Count(record => NodeKind(record) == "directory"));
        Assert.Equal(audioFiles, audioTree.Count(record => record.Kind == CatalogItemKind.File));
        Assert.Equal(audioFolders, audioTree.Count(record => NodeKind(record) == "directory"));
        Assert.Equal(3 + wholeFiles + wholeFolders + audioFiles + audioFolders, records.Count);
        return (wholeDisc, audioDisc);
    }

    private static void AssertDiscMetadata(CatalogItem disc, string location, string indexCode, string barcode)
    {
        Assert.Equal(location, Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(
            disc.Properties[ZdcCatalogMapper.ItemLocationKey])["name"]);
        Assert.Equal(indexCode, disc.Properties[ZdcCatalogMapper.IndexCodeKey]);
        Assert.Equal(barcode, disc.Properties[ZdcCatalogMapper.BarcodeKey]);
        Assert.False(disc.Properties.ContainsKey(ZdcCatalogMapper.CoverKey));
    }

    private static IEnumerable<CatalogItem> Descendants(string parentId, ILookup<string?, CatalogItem> children)
    {
        foreach (var child in children[parentId])
        {
            yield return child;
            foreach (var descendant in Descendants(child.Id, children))
            {
                yield return descendant;
            }
        }
    }

    private static CatalogItem NewDisc(string id, string? parentId, string name, string location, string code, string barcode) =>
        new(id, name, CatalogItemKind.Media)
        {
            ParentId = parentId,
            Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection
            {
                [ZdcCatalogMapper.ItemLocationKey] = new Dictionary<string, object?> { ["name"] = location },
                [ZdcCatalogMapper.IndexCodeKey] = code,
                [ZdcCatalogMapper.BarcodeKey] = barcode
            }
        };

    private static void AddDiscTree(List<CatalogItem> rows, string discId, int fileCount, int folderCount)
    {
        for (var index = 0; index < folderCount; index++)
        {
            var name = $"{discId}-{index}";
            rows.Add(new CatalogItem(name, name, CatalogItemKind.Folder) { ParentId = discId });
        }

        for (var index = 0; index < fileCount; index++)
        {
            var parentId = $"{discId}-{index % folderCount}";
            rows.Add(new CatalogItem($"{discId}/file-{index}", FileName(index), CatalogItemKind.File)
            {
                ParentId = parentId,
                Size = 100 + index,
                Properties = new SkyCD.SDK.Database.Catalog.Properties.PropertiesCollection { [ZdcCatalogMapper.AttributesKey] = "32" }
            });
        }
    }

    private static string FileName(int index) => $"file-{index}-{index * 2654435761U:X8}.dat";

    private static int ReadInt32At(Stream source, long offset)
    {
        source.Position = offset;
        Span<byte> bytes = stackalloc byte[4];
        source.ReadExactly(bytes);
        return BinaryPrimitives.ReadInt32LittleEndian(bytes);
    }

    private static void AssertMember(ZdcMember member, string name, int chunks, int payloadBytes, string sha256)
    {
        Assert.Equal(name, member.FileName);
        Assert.Equal(chunks, member.DataHeaders.Count);
        Assert.Equal(payloadBytes, member.Payload.Length);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(member.Payload)));
    }

    private static string? NodeKind(CatalogItem record) =>
        record.Properties.GetValueOrDefault(ZdcCatalogMapper.NodeKindKey) as string;
}
