using SkyCD.SDK.Services;
using SkyCD.SDK.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Exceptions;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Export;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Import;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Models;
using SkyCD.Plugin.FileFormat.CDCatalogExpert.Parsing;

namespace SkyCD.Plugin.FileFormat.CDCatalogExpert;

/// <summary>
/// File format capability plugin for CD Catalog Expert 9.x catalogs
/// (<c>.zdc</c>, <c>chunkSize = 4096</c>).
/// </summary>
/// <remarks>
/// Reads a container into the shared flat node rows and writes rows back to a
/// byte-identical archive when the catalog is unchanged: header profile
/// values, reserved blobs, member fields, chunk reserved words, and payload
/// bytes round-trip verbatim while chains, counts, checksums, and AACS
/// envelopes are recomputed. Encrypted containers and members are rejected
/// with <see cref="ZdcEncryptionNotSupportedException"/> instead of emitting
/// corrupt data.
/// </remarks>
public sealed class ZdcPlugin : IFileReader, IFileWriter, IContentAwareFileFormatCapability
{
    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "cd-catalog-expert-zdc",
            DisplayName: "CD Catalog Expert 9.x Catalog",
            Extensions: [".zdc"],
            MimeTypes: ["application/x-cdcatalogexpert-catalog"],
            CanRead: true,
            CanWrite: true);

    public async Task<IReadOnlyList<FileFormatDataLossItem>> AssessDataLossAsync(string fileName,
        ICatalog catalog, CancellationToken cancellationToken = default)
    {
        var records = catalog.Items.GetAll(cancellationToken);
        var entries = new List<FileFormatDataLossEntry>();
        await foreach (var record in records.WithCancellation(cancellationToken))
        {
            var properties = record.Properties.ToDictionary(static pair => pair.Key,
                static pair => Convert.ToString(pair.Value, CultureInfo.InvariantCulture), StringComparer.Ordinal);
            entries.Add(new FileFormatDataLossEntry(record.Id, record.ParentId, record.Name, record.Kind.ToString(),
                record.Size, record.Status, properties)
            { ContentsState = record.ContentsState.ToString() });
        }

        return FileFormatDataLossAssessmentBuilder.AssessEntries(
            new FileFormatDataLossRequest(SupportedFormat.FormatId, fileName, entries, [], CultureInfo.CurrentUICulture.Name),
            FileFormatEntryFieldSupport.Id | FileFormatEntryFieldSupport.ParentId |
            FileFormatEntryFieldSupport.Kind | FileFormatEntryFieldSupport.Size | FileFormatEntryFieldSupport.Properties);
    }

    /// <summary>
    /// Claims a stream only when the file name carries the <c>.zdc</c>
    /// extension and the content starts with the <c>AAMVHFSS</c> container
    /// signature (plus the profile magic, chunk size, and chunk-aligned
    /// length). Preserves the stream position.
    /// </summary>
    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (!stream.CanRead)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(fileName) &&
            !string.Equals(Path.GetExtension(fileName), ".zdc", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var initialPosition = stream.CanSeek ? stream.Position : -1;
        try
        {
            var header = new byte[ZdcFormat.HeaderSize];
            if (ReadFull(stream, header) < header.Length)
            {
                return false;
            }

            for (var i = 0; i < ZdcFormat.ContainerMagic.Length; i++)
            {
                if (header[ZdcFormat.ContainerMagicOffset + i] != ZdcFormat.ContainerMagic[i])
                {
                    return false;
                }
            }

            for (var i = 0; i < ZdcFormat.ProfileMagic.Length; i++)
            {
                if (header[ZdcFormat.ProfileMagicOffset + i] != ZdcFormat.ProfileMagic[i])
                {
                    return false;
                }
            }

            var chunkSize = (uint)(header[ZdcFormat.ChunkSizeOffset]
                | (header[ZdcFormat.ChunkSizeOffset + 1] << 8)
                | (header[ZdcFormat.ChunkSizeOffset + 2] << 16)
                | (header[ZdcFormat.ChunkSizeOffset + 3] << 24));
            if (chunkSize != ZdcFormat.ChunkSize)
            {
                return false;
            }

            if (stream.CanSeek)
            {
                if (stream.Length < ZdcFormat.HeaderSize ||
                    ((stream.Length - ZdcFormat.ChunkBaseOffset) % ZdcFormat.ChunkSize) != 0)
                {
                    return false;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (initialPosition >= 0 && stream.CanSeek)
            {
                stream.Position = initialPosition;
            }
        }
    }

    public async Task ReadAsync(string sourcePath, ICatalog catalog, CancellationToken cancellationToken = default)
    {
        var metadata = new Dictionary<string, object?>(StringComparer.Ordinal);
        await catalog.Items.ReplaceAsync(ReadRecordsAsync(sourcePath, metadata, cancellationToken), cancellationToken);
        foreach (var (name, value) in metadata)
        {
            catalog.Properties[name] = value;
        }
    }

    private static async IAsyncEnumerable<CatalogItem> ReadRecordsAsync(string path,
        Dictionary<string, object?> metadata, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var source = File.OpenRead(path);
        var document = await Task.Run(() => ReadDocument(source, Path.GetFileName(path), cancellationToken),
            cancellationToken).ConfigureAwait(false);
        metadata[ZdcCatalogMapper.CatalogMetadataKey] = document.CatalogMetadata;
        foreach (var row in document.Records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return row;
        }
        metadata["importSummary"] = document.Summary;
    }

    public async Task<long> WriteAsync(string destinationPath, ICatalog catalog,
        CancellationToken cancellationToken = default)
    {
        var records = catalog.Items.GetAll(cancellationToken);
        var rows = new List<CatalogItem>();
        await foreach (var record in records.WithCancellation(cancellationToken))
        {
            rows.Add(record);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var database = ZdcCatalogMapper.ToDatabase(rows, Path.GetFileNameWithoutExtension(destinationPath), catalog.Properties);
        await using var target = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await Task.Run(() => ZdcWriter.Write(target, database, cancellationToken), cancellationToken).ConfigureAwait(false);
        return target.Length;
    }

    private static ZdcReportDocument ReadDocument(Stream source, string fileName, CancellationToken cancellationToken)
    {
        var database = ZdcReader.Read(source, cancellationToken);
        var parsed = ZdcCatalogParser.Read(database, cancellationToken);
        return ZdcCatalogMapper.BuildReport(parsed, database, Path.GetFileNameWithoutExtension(fileName));
    }

    private static int ReadFull(Stream stream, byte[] buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var read = stream.Read(buffer, total, buffer.Length - total);
            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }
}
