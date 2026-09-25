using DolphinGbx.Core.Container;
using GBX.NET;
using GBX.NET.Engines.Game;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;

namespace DolphinGbx.Core.Thumbnail;

/// <summary>
/// Recovers the header JPEG (raw scan, then GBX.NET) and encodes a right-way-up PNG.
/// Does not reference GBX.NET.LZO.
/// </summary>
public static class ThumbnailExtractor
{
    private static ReadOnlySpan<byte> OpenMarker => "<Thumbnail.jpg>"u8;
    private static ReadOnlySpan<byte> CloseMarker => "</Thumbnail.jpg>"u8;

    public static byte[]? TryGetStoredJpeg(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return TryGetStoredJpeg(bytes);
    }

    public static byte[]? TryGetStoredJpeg(ReadOnlyMemory<byte> file) =>
        TryRawJpeg(file) ?? TryGbxNetJpeg(file);

    public static byte[]? TryRawJpeg(ReadOnlyMemory<byte> file)
    {
        try
        {
            var layout = GbxContainerReader.Read(file.Span);
            foreach (var chunk in layout.HeaderChunks)
            {
                if (chunk.ChunkId != 0x03043007 || chunk.Bytes > int.MaxValue || chunk.FileOffset > int.MaxValue)
                {
                    continue;
                }

                var payload = file.Slice((int)chunk.FileOffset, (int)chunk.Bytes);
                try
                {
                    var jpeg = ThumbnailChunkReader.GetJpeg(payload);
                    if (IsJpeg(jpeg.Span))
                    {
                        return jpeg.ToArray();
                    }
                }
                catch (InvalidDataException)
                {
                    // Marker scan below still recovers a JPEG when the structured trailer is odd.
                }
            }
        }
        catch (InvalidDataException)
        {
        }
        catch (NotSupportedException)
        {
        }

        var sliced = SliceMarkers(file.Span);
        return IsJpeg(sliced) ? sliced.ToArray() : null;
    }

    public static byte[]? TryGbxNetJpeg(ReadOnlyMemory<byte> file)
    {
        try
        {
            using var stream = new MemoryStream(file.ToArray(), writable: false);
            if (Gbx.ParseHeaderNode(stream) is CGameCtnChallenge map
                && map.Thumbnail is { Length: > 0 } jpeg
                && IsJpeg(jpeg))
            {
                return jpeg.ToArray();
            }
        }
        catch (Exception)
        {
            // Header parse throws on a truncated or non-map buffer. Absence is null, never a throw.
            return null;
        }

        return null;
    }

    public static byte[]? TryRenderPng(string path, int maxEdge)
    {
        var jpeg = TryGetStoredJpeg(path);
        return jpeg is null ? null : EncodeFlippedPng(jpeg, maxEdge);
    }

    public static byte[]? TryRenderPng(ReadOnlyMemory<byte> file, int maxEdge)
    {
        var jpeg = TryGetStoredJpeg(file);
        return jpeg is null ? null : EncodeFlippedPng(jpeg, maxEdge);
    }

    /// <summary>Vertically flips the stored JPEG and encodes PNG. Shrinks only when <paramref name="maxEdge"/> is smaller than the image.</summary>
    public static byte[] EncodeFlippedPng(ReadOnlySpan<byte> jpeg, int? maxEdge = null)
    {
        using var image = Image.Load(jpeg);
        image.Mutate(ctx => ctx.Flip(FlipMode.Vertical));
        if (maxEdge is > 0 && (image.Width > maxEdge || image.Height > maxEdge))
        {
            image.Mutate(ctx => ctx.Resize(new ResizeOptions
            {
                Size = new Size(maxEdge.Value, maxEdge.Value),
                Mode = ResizeMode.Max,
                Sampler = KnownResamplers.Lanczos3,
            }));
        }

        using var output = new MemoryStream();
        image.Save(output, new PngEncoder());
        return output.ToArray();
    }

    private static byte[] SliceMarkers(ReadOnlySpan<byte> file)
    {
        var start = file.IndexOf(OpenMarker);
        if (start < 0)
        {
            return [];
        }

        start += OpenMarker.Length;
        var rest = file[start..];
        var end = rest.IndexOf(CloseMarker);
        if (end <= 0)
        {
            return [];
        }

        return rest[..end].ToArray();
    }

    private static bool IsJpeg(ReadOnlySpan<byte> data) =>
        data.Length >= 4 && data[0] == 0xFF && data[1] == 0xD8;
}
