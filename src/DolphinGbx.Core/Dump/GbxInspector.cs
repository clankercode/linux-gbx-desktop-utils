// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using System.Collections;
using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Xml.Linq;
using DolphinGbx.Core.Container;
using DolphinGbx.Core.Thumbnail;
using GBX.NET;
using GBX.NET.Engines.Game;
using GBX.NET.Engines.MwFoundations;
using GBX.NET.Exceptions;
using GBX.NET.Managers;
using GBX.NET.Serialization.Chunking;

namespace DolphinGbx.Core.Dump;

public static class GbxInspector
{
    public const string BodyNotDecompressed = "body was not decompressed";

    public static readonly object ParseGate = new();

    public static GbxDocument Inspect(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var bytes = File.ReadAllBytes(path);
        return Inspect(path, bytes);
    }

    public static GbxDocument Inspect(string path, ReadOnlyMemory<byte> bytes)
    {
        lock (ParseGate)
        {
            return InspectLocked(path, bytes);
        }
    }

    private static GbxDocument InspectLocked(string path, ReadOnlyMemory<byte> bytes)
    {
        GbxFileLayout? layout = null;
        string? containerError = null;
        try
        {
            layout = GbxContainerReader.Read(bytes.Span);
        }
        catch (Exception ex) when (ex is InvalidDataException or NotSupportedException or IOException)
        {
            containerError = ex.Message;
        }

        var banner = default(string);
        CMwNod? node = null;
        Exception? bodyException = null;
        var compressed = layout?.BodyCompression == 'C';
        if (compressed && !CodecsReady())
        {
            banner = BodyNotDecompressed;
        }
        else
        {
            try
            {
                using var stream = new MemoryStream(bytes.ToArray(), writable: false);
                var gbx = Gbx.Parse(stream, new GbxReadSettings
                {
                    IgnoreExceptionsInBody = true,
                    SafeSkippableChunks = true,
                });
                node = gbx.Node;
                bodyException = gbx.Body.Exception;
            }
            catch (Exception ex) when (ex is LzoNotDefinedException or ZLibNotDefinedException)
            {
                banner = BodyNotDecompressed;
            }
            catch (Exception ex)
            {
                banner = ex.GetType().Name + ": " + ex.Message;
            }
        }

        if (node is null)
        {
            try
            {
                using var header = new MemoryStream(bytes.ToArray(), writable: false);
                node = Gbx.ParseHeaderNode(header);
            }
            catch (Exception ex)
            {
                banner ??= ex.GetType().Name + ": " + ex.Message;
            }
        }

        var map = node as CGameCtnChallenge;
        byte[]? thumbnail = null;
        try
        {
            var jpeg = ThumbnailExtractor.TryGetStoredJpeg(bytes);
            if (jpeg is not null)
            {
                thumbnail = ThumbnailExtractor.EncodeFlippedPng(jpeg);
            }
        }
        catch (Exception)
        {
            thumbnail = null;
        }

        var embedded = ReadEmbedded(map);
        return new GbxDocument
        {
            FilePath = path,
            ThumbnailPng = thumbnail,
            Summary = Summary(path, bytes.Length, layout, map, node, embedded.EntryCount),
            Container = Container(layout, containerError),
            HeaderXml = PrettyXml(HeaderXml(map, node)),
            BodyBanner = JoinBanner(banner, bodyException),
            Body = node is null ? BodyNode.Leaf("body: unavailable") : NodeWalker.Walk(node),
            Chunks = Chunks(layout, node),
            Embedded = new DocumentSection
            {
                Title = "Embedded",
                Rows = embedded.Rows,
            },
        };
    }

    private static bool CodecsReady()
    {
        if (Gbx.LZO is null)
        {
            return false;
        }

        try
        {
            _ = Gbx.ZLib;
            return true;
        }
        catch (ZLibNotDefinedException)
        {
            return false;
        }
    }

    private static DocumentSection Summary(
        string path,
        int fileSize,
        GbxFileLayout? layout,
        CGameCtnChallenge? map,
        CMwNod? node,
        int embeddedCount)
    {
        var rows = new List<DumpRow>
        {
            new("file", Path.GetFileName(path)),
            new("file size", fileSize.ToString(CultureInfo.InvariantCulture)),
            new("body compressed size", layout?.BodyCompressedSize?.ToString(CultureInfo.InvariantCulture) ?? ""),
        };

        if (map is not null)
        {
            rows.Add(new("name", Read(() => map.MapName)));
            rows.Add(new("uid", Read(() => map.MapUid)));
            rows.Add(new("author login", Read(() => map.AuthorLogin)));
            rows.Add(new("author nickname", Read(() => map.AuthorNickname)));
            rows.Add(new("author zone", Read(() => map.AuthorZone)));
            rows.Add(new("author time", Read(() => map.AuthorTime?.ToString())));
            rows.Add(new("gold time", Read(() => map.GoldTime?.ToString())));
            rows.Add(new("silver time", Read(() => map.SilverTime?.ToString())));
            rows.Add(new("bronze time", Read(() => map.BronzeTime?.ToString())));
            rows.Add(new("laps", Read(() => map.NbLaps.ToString(CultureInfo.InvariantCulture))));
            rows.Add(new("mode", Read(() => map.Mode.ToString())));
            rows.Add(new("decoration", Read(() => map.Decoration?.ToString())));
            rows.Add(new("map size", Read(() => map.Size.ToString())));
            rows.Add(new("block count", Read(() => (map.Blocks?.Count ?? 0).ToString(CultureInfo.InvariantCulture))));
            rows.Add(new("item count", Read(() => (map.AnchoredObjects?.Count ?? 0).ToString(CultureInfo.InvariantCulture))));
            rows.Add(new("embedded count", embeddedCount.ToString(CultureInfo.InvariantCulture)));
            rows.Add(new("password", string.IsNullOrEmpty(map.Password) ? "absent" : "present"));
            rows.Add(new("hashed password", HashedPresent(map) ? "present" : "absent"));
        }
        else if (node is not null)
        {
            rows.Add(new("class", node.GetType().Name));
            var ident = node.GetType().GetProperty("Ident")?.GetValue(node)?.ToString();
            if (!string.IsNullOrEmpty(ident))
            {
                rows.Add(new("ident", ident));
            }
        }

        return new DocumentSection { Title = "Summary", Rows = rows };
    }

    private static bool HashedPresent(CGameCtnChallenge map)
    {
        try
        {
            return map.HashedPassword is { } hash && hash != Checksum128.Zero;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static DocumentSection Container(GbxFileLayout? layout, string? error)
    {
        if (layout is null)
        {
            return new DocumentSection
            {
                Title = "Container",
                Banner = error,
                Rows = [],
            };
        }

        var className = ClassManager.GetName(layout.ClassId & 0xFFFFF000) ?? "";
        var rows = new List<DumpRow>
        {
            new("magic", "GBX"),
            new("version", layout.Version.ToString(CultureInfo.InvariantCulture)),
            new("format", layout.Format.ToString()),
            new("ref compression", layout.RefTableCompression.ToString()),
            new("body compression", layout.BodyCompression.ToString()),
            new("class id", $"0x{layout.ClassId:X8}"),
            new("class name", className),
            new("node count", layout.NumNodes.ToString(CultureInfo.InvariantCulture)),
            new("header user-data size", layout.UserDataSize.ToString(CultureInfo.InvariantCulture)),
        };
        foreach (var chunk in layout.HeaderChunks)
        {
            rows.Add(new(
                $"chunk 0x{chunk.ChunkId:X8}",
                $"{chunk.Name} size={chunk.Bytes.ToString(CultureInfo.InvariantCulture)}"));
        }

        return new DocumentSection { Title = "Container", Rows = rows };
    }

    private static DocumentSection Chunks(GbxFileLayout? layout, CMwNod? node)
    {
        var rows = new List<DumpRow>();
        if (node is not null)
        {
            var headerLeft = layout?.HeaderChunks.ToList() ?? [];
            foreach (var chunk in EnumerateChunks(node))
            {
                var size = TakeHeaderSize(headerLeft, chunk.Id);
                rows.Add(new($"0x{chunk.Id:X8}", DescribeChunk(chunk, size)));
            }
        }
        else if (layout is not null)
        {
            foreach (var chunk in layout.HeaderChunks)
            {
                var className = ClassManager.GetName(chunk.ChunkId & 0xFFFFF000) ?? "";
                rows.Add(new(
                    $"0x{chunk.ChunkId:X8}",
                    $"{className} header known heavy={chunk.Heavy} size={chunk.Bytes.ToString(CultureInfo.InvariantCulture)}"));
            }
        }

        return new DocumentSection { Title = "Chunks", Rows = rows };
    }

    private static IEnumerable<IChunk> EnumerateChunks(CMwNod node)
    {
        var chunks = node.Chunks;
        if (chunks is IEnumerable<IChunk> typed)
        {
            return typed;
        }

        if (chunks is IEnumerable untyped)
        {
            return untyped.OfType<IChunk>();
        }

        return [];
    }

    private static long? TakeHeaderSize(List<HeaderChunkInfo> headerLeft, uint id)
    {
        var index = headerLeft.FindIndex(chunk => chunk.ChunkId == id);
        if (index < 0)
        {
            return null;
        }

        var size = headerLeft[index].Bytes;
        headerLeft.RemoveAt(index);
        return size;
    }

    private static string DescribeChunk(IChunk chunk, long? headerSize)
    {
        var kind = chunk switch
        {
            IHeaderChunk => "header",
            ISkippableChunk => "skippable",
            _ => "normal",
        };
        var known = chunk.GetType().Name is "SkippableChunk" or "HeaderChunk" ? "unknown" : "known";
        var className = ClassManager.GetName(chunk.Id & 0xFFFFF000) ?? "";
        var version = chunk is IVersionable ? chunk.GetType().GetProperty("Version")?.GetValue(chunk)?.ToString() : null;
        var heavy = chunk is IHeaderChunk header && header.IsHeavy;
        var dataLength = chunk is ISkippableChunk skippable ? skippable.Data?.Length : null;
        var text =
            $"{className} {kind} {known} version={version ?? ""} heavy={heavy} ignore={chunk.Ignore} data={(dataLength?.ToString(CultureInfo.InvariantCulture) ?? "")}";
        if (headerSize is not null)
        {
            text += $" size={headerSize.Value.ToString(CultureInfo.InvariantCulture)}";
        }

        foreach (var property in chunk.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (property.Name.Length >= 2 && property.Name[0] == 'U' && char.IsDigit(property.Name[1]))
            {
                try
                {
                    text += $" {property.Name}={property.GetValue(chunk)}";
                }
                catch (Exception ex)
                {
                    text += $" {property.Name}=getter failed: {ex.GetType().Name}";
                }
            }
        }

        return text;
    }

    private readonly record struct EmbeddedListing(int EntryCount, List<DumpRow> Rows);

    private static EmbeddedListing ReadEmbedded(CGameCtnChallenge? map)
    {
        if (map?.EmbeddedZipData is not { Length: > 0 })
        {
            return new(0, [new DumpRow("entries", "0")]);
        }

        try
        {
            using var archive = map.OpenReadEmbeddedZipData();
            var rows = new List<DumpRow>(archive.Entries.Count);
            foreach (var entry in archive.Entries)
            {
                var ident = ItemIdent(entry);
                var value = ident is null
                    ? $"size={entry.Length.ToString(CultureInfo.InvariantCulture)}"
                    : $"size={entry.Length.ToString(CultureInfo.InvariantCulture)} ident={ident}";
                rows.Add(new(entry.FullName, value));
            }

            if (rows.Count == 0)
            {
                rows.Add(new("entries", "0"));
            }

            return new(archive.Entries.Count, rows);
        }
        catch (Exception ex)
        {
            return new(0, [new DumpRow("error", ex.GetType().Name + ": " + ex.Message)]);
        }
    }

    private static string? ItemIdent(ZipArchiveEntry entry)
    {
        if (!entry.FullName.EndsWith(".Item.Gbx", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            using var entryStream = entry.Open();
            using var copy = new MemoryStream();
            entryStream.CopyTo(copy);
            copy.Position = 0;
            var node = Gbx.ParseHeaderNode(copy);
            return node?.GetType().GetProperty("Ident")?.GetValue(node)?.ToString();
        }
        catch (Exception ex)
        {
            return ex.GetType().Name;
        }
    }

    private static string HeaderXml(CGameCtnChallenge? map, CMwNod? node)
    {
        if (!string.IsNullOrEmpty(map?.Xml))
        {
            return map.Xml;
        }

        var xml = node?.GetType().GetProperty("Xml")?.GetValue(node) as string;
        return string.IsNullOrEmpty(xml) ? "" : xml;
    }

    private static string PrettyXml(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml))
        {
            return "";
        }

        try
        {
            return XDocument.Parse(xml).ToString();
        }
        catch (System.Xml.XmlException)
        {
            return xml;
        }
    }

    private static string? JoinBanner(string? banner, Exception? bodyException)
    {
        if (bodyException is null)
        {
            return banner;
        }

        var detail = bodyException.GetType().Name + ": " + bodyException.Message;
        return banner is null ? detail : banner + " " + detail;
    }

    private static string Read(Func<string?> read)
    {
        try
        {
            return read() ?? "";
        }
        catch (Exception ex)
        {
            return $"({ex.GetType().Name}: {ex.Message})";
        }
    }
}
