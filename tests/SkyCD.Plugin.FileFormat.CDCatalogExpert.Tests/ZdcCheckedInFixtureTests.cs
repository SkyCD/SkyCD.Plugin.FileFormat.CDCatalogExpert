using SkyCD.SDK.Properties;
using SkyCD.SDK.Models;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Import;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Models;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Parsing;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert.Tests;

/// <summary>
/// The checked-in fixtures plus their expectation files are the compatibility
/// oracle for normal development and CI.
/// </summary>
public sealed class ZdcCheckedInFixtureTests
{
    private readonly ZdcPlugin plugin = new();

    private static string FixturePath(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        Assert.True(File.Exists(path), $"fixture '{name}' was not copied to the output directory.");
        return path;
    }

    [Fact]
    public async Task ReadAsync_SampleFixture_MatchesManifest()
    {
        var manifestJson = await File.ReadAllTextAsync(FixturePath("sample.manifest.json"));
        using var manifest = JsonDocument.Parse(manifestJson);
        var expectedMembers = manifest.RootElement.GetProperty("members").EnumerateArray().ToList();

        var bytes = await File.ReadAllBytesAsync(FixturePath("sample.zdc"));
        Assert.Equal(
            manifest.RootElement.GetProperty("container").GetProperty("totalBytes").GetInt32(),
            bytes.Length);

        using (var stream = ZdcFixture.StreamOf(bytes))
        {
            var database = ZdcReader.Read(stream);
            Assert.Equal(expectedMembers.Count, database.Members.Count);
            foreach (var expected in expectedMembers)
            {
                var name = expected.GetProperty("name").GetString();
                var member = Assert.Single(database.Members, m => string.Equals(m.FileName, name, StringComparison.Ordinal));
                Assert.Equal(expected.GetProperty("payloadBytes").GetInt32(), member.Payload.Length);
                Assert.Equal(
                    expected.GetProperty("payloadSha256").GetString(),
                    Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(member.Payload)));
            }
        }

        using var readStream = ZdcFixture.StreamOf(bytes);
        var document = await ZdcFixture.ReadReportAsync(plugin, readStream, "sample.zdc");
        Assert.Equal("Sample Catalog", document.CatalogMetadata["ZdcCatalogName"]);
        Assert.Equal(2, document.Records.Count(r => r.Kind == CatalogItemKind.Media));
    }

    [Fact]
    public void Read_SampleFixture_RewritesByteIdentical()
    {
        var bytes = File.ReadAllBytes(FixturePath("sample.zdc"));
        using var stream = new MemoryStream(bytes, writable: false);
        var restored = ZdcReader.Read(stream);
        Assert.Equal(bytes, ZdcFixture.Serialize(restored));
    }

    [Theory]
    [InlineData("minimal.zdc", "minimal.expected.json")]
    [InlineData("full.zdc", "full.expected.json")]
    [InlineData("boundary.zdc", "boundary.expected.json")]
    public async Task ReadAsync_CheckedInFixture_MatchesExpectation(
        string containerName,
        string expectationName)
    {
        using var expectation = JsonDocument.Parse(
            await File.ReadAllTextAsync(FixturePath(expectationName)));
        var expected = expectation.RootElement;

        using var stream = ZdcFixture.StreamOf(await File.ReadAllBytesAsync(FixturePath(containerName)));
        var document = await ZdcFixture.ReadReportAsync(plugin, stream, containerName);

        Assert.Equal(expected.GetProperty("catalogName").GetString(), document.CatalogMetadata["ZdcCatalogName"]);

        var media = document.Records.Where(r => r.Kind == CatalogItemKind.Media).ToList();
        Assert.Equal(expected.GetProperty("media").GetArrayLength(), media.Count);
        foreach (var expectedMedia in expected.GetProperty("media").EnumerateArray())
        {
            var actual = Assert.Single(media, m => m.Name == expectedMedia.GetProperty("name").GetString());
            var props = actual.Properties;
            foreach (var field in expectedMedia.GetProperty("fields").EnumerateObject())
            {
                var value = field.Name == ZdcCatalogMapper.ItemLocationKey
                    ? Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(
                        props.GetValueOrDefault(ZdcCatalogMapper.ItemLocationKey))["name"]?.ToString()
                    : props[field.Name]?.ToString();
                Assert.Equal(field.Value.GetString(), value);
            }
        }

        var files = document.Records.Where(r => r.Kind == CatalogItemKind.File).ToList();
        Assert.Equal(expected.GetProperty("files").GetArrayLength(), files.Count);
        foreach (var expectedFile in expected.GetProperty("files").EnumerateArray())
        {
            var actual = Assert.Single(files, f => f.Name == expectedFile.GetProperty("name").GetString());
            Assert.Equal(expectedFile.GetProperty("size").GetString(), ZdcCatalogMapper.ReadSize(actual));
            var props = actual.Properties;
            Assert.Equal(expectedFile.GetProperty("attributes").GetString(), props["ZdcAttributes"]?.ToString());
        }

        var folders = document.Records.Where(r => Kind(r) == "directory").ToList();
        Assert.Equal(expected.GetProperty("directories").GetInt32(), folders.Count);

        var members = ZdcReader.Read(ZdcFixture.StreamOf(await File.ReadAllBytesAsync(FixturePath(containerName))))
            .Members;
        Assert.Equal(expected.GetProperty("members").GetArrayLength(), members.Count);
        foreach (var expectedMember in expected.GetProperty("members").EnumerateArray())
        {
            var name = expectedMember.GetProperty("name").GetString();
            var member = Assert.Single(members, m => string.Equals(m.FileName, name, StringComparison.Ordinal));
            Assert.Equal(
                expectedMember.GetProperty("sha256").GetString(),
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(member.Payload)));
        }

        foreach (var warning in expected.GetProperty("warnings").EnumerateArray())
        {
            Assert.Contains(warning.GetString(), document.Summary.SkippedReasons);
        }
    }

    [Theory]
    [InlineData("malformed/missing-member.zdc", "missing disc-tree member")]
    [InlineData("malformed/bad-guid.zdc", "not a valid GUID")]
    [InlineData("malformed/invalid-number.zdc", "invalid signed decimal value")]
    [InlineData("malformed/invalid-encoding.zdc", "not well-formed XML")]
    [InlineData("malformed/invalid-xml.zdc", "well-formed")]
    [InlineData("malformed/excessive-depth.zdc", "nesting exceeds")]
    public async Task ReadAsync_MalformedFixture_ReturnsFailure(string containerName, string expectedError)
    {
        using var stream = ZdcFixture.StreamOf(await File.ReadAllBytesAsync(FixturePath(containerName)));
        var result = await Assert.ThrowsAnyAsync<Exception>(() => ZdcFixture.ReadReportAsync(plugin, stream, Path.GetFileName(containerName)));
        Assert.Contains(expectedError, result.Message);
    }

    [Fact]
    public async Task ReadAsync_CorruptContainerFixture_ReturnsFailure()
    {
        using var stream = ZdcFixture.StreamOf(await File.ReadAllBytesAsync(FixturePath("malformed/corrupt-container.zdc")));
        var result = await Assert.ThrowsAnyAsync<Exception>(() => ZdcFixture.ReadReportAsync(plugin, stream, "corrupt-container.zdc"));
        Assert.NotEmpty(result.Message ?? string.Empty);
    }

    private static string? Kind(CatalogItem row) =>
        row.Properties.TryGetValue("ZdcNodeKind", out var kind)
            ? kind?.ToString()
            : null;
}
