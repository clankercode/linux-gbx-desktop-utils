// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using DolphinGbx.Core.Container;
using GBX.NET;
using GBX.NET.Engines.Game;
using SkiaSharp;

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
        using var decoded = SKBitmap.Decode(jpeg.ToArray());
        if (decoded is null)
        {
            throw new InvalidDataException("stored thumbnail is not a decodable image");
        }

        using var flipped = FlipVertical(decoded);
        using var scaled = ResizeToFit(flipped, maxEdge);
        using var image = SKImage.FromBitmap(scaled);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>Mirrors the bitmap across its horizontal centre line.</summary>
    private static SKBitmap FlipVertical(SKBitmap source)
    {
        var target = new SKBitmap(source.Info);
        using var canvas = new SKCanvas(target);
        // 1:1 copy: no sampling keeps the mirror pixel-exact.
        canvas.Scale(1, -1, 0, source.Height / 2f);
        canvas.DrawBitmap(source, 0, 0);
        canvas.Flush();
        return target;
    }

    /// <summary>Scales the bitmap down so it fits in <paramref name="maxEdge"/>. Never upscales.</summary>
    private static SKBitmap ResizeToFit(SKBitmap source, int? maxEdge)
    {
        if (maxEdge is not > 0 || (source.Width <= maxEdge && source.Height <= maxEdge))
        {
            return source.Copy();
        }

        var scale = Math.Min((float)maxEdge.Value / source.Width, (float)maxEdge.Value / source.Height);
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));

        var target = new SKBitmap(width, height, source.ColorType, source.AlphaType);
        using var canvas = new SKCanvas(target);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        canvas.DrawBitmap(source, new SKRect(0, 0, source.Width, source.Height), new SKRect(0, 0, width, height), paint);
        canvas.Flush();
        return target;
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
