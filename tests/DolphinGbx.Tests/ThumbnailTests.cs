// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using DolphinGbx.Core.Thumbnail;
using SkiaSharp;

namespace DolphinGbx.Tests;

public class ThumbnailTests
{
    [Fact]
    public void MapJpeg_IsNonEmpty_AndFlipMatchesMagick()
    {
        var path = Fixtures.PathOf("Unnamed2.Map.Gbx");
        var jpeg = ThumbnailExtractor.TryGetStoredJpeg(path);
        Assert.NotNull(jpeg);
        Assert.NotEmpty(jpeg);
        Assert.Equal(0xFF, jpeg[0]);
        Assert.Equal(0xD8, jpeg[1]);

        var raw = ThumbnailExtractor.TryRawJpeg(File.ReadAllBytes(path));
        var viaNet = ThumbnailExtractor.TryGbxNetJpeg(File.ReadAllBytes(path));
        Assert.NotNull(raw);
        Assert.NotNull(viaNet);
        Assert.NotEmpty(raw);
        Assert.NotEmpty(viaNet);

        var flipped = ThumbnailExtractor.EncodeFlippedPng(jpeg);
        var dir = Directory.CreateTempSubdirectory("dolphin-gbx-flip");
        try
        {
            var jpegPath = Path.Combine(dir.FullName, "stored.jpg");
            var expectedPath = Path.Combine(dir.FullName, "flipped.png");
            var actualPath = Path.Combine(dir.FullName, "ours.png");
            var unflippedPath = Path.Combine(dir.FullName, "unflipped.png");
            File.WriteAllBytes(jpegPath, jpeg);
            File.WriteAllBytes(actualPath, flipped);
            RunMagick(jpegPath, "-flip", "png:" + expectedPath);
            RunMagick(jpegPath, "png:" + unflippedPath, "");

            using var expected = SKBitmap.Decode(expectedPath);
            using var actual = SKBitmap.Decode(actualPath);
            Assert.Equal(expected.Width, actual.Width);
            Assert.Equal(expected.Height, actual.Height);
            var flippedDistance = MagickNormalized(expectedPath, actualPath);
            var storedDistance = MagickNormalized(unflippedPath, actualPath);
            Assert.True(flippedDistance < 0.02, $"flip differed from magick -flip by {flippedDistance}");
            Assert.True(storedDistance > 0.1, $"flipped PNG matched the raw stored orientation ({storedDistance})");
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public void MissingThumbnail_AndTruncatedBuffer_ReturnNullWithoutThrowing()
    {
        var autosave = File.ReadAllBytes(Fixtures.PathOf("AutoSave15.Map.Gbx"));
        Assert.Null(ThumbnailExtractor.TryGetStoredJpeg(autosave));
        Assert.Null(ThumbnailExtractor.TryRenderPng(autosave, 128));

        var truncated = autosave.AsSpan(0, 24).ToArray();
        Assert.Null(ThumbnailExtractor.TryGetStoredJpeg(truncated));
        Assert.Null(ThumbnailExtractor.TryRawJpeg(truncated));
        Assert.Null(ThumbnailExtractor.TryGbxNetJpeg(truncated));
    }

    [Fact]
    public void Thumbnailer_WritesShrinkOnlyPng_AndFailsWithOneStderrLine()
    {
        var host = Fixtures.BuiltHost("GbxThumbnailer", "gbx-thumbnailer");
        var map = Fixtures.PathOf("Unnamed2.Map.Gbx");
        var jpeg = ThumbnailExtractor.TryGetStoredJpeg(map);
        Assert.NotNull(jpeg);
        var flipped = ThumbnailExtractor.EncodeFlippedPng(jpeg);
        using var source = SKBitmap.Decode(SKData.CreateCopy(flipped));

        var dir = Directory.CreateTempSubdirectory("dolphin-gbx-thumb");
        try
        {
            var large = Path.Combine(dir.FullName, "large.png");
            var (code, _, err) = Run(host, map, large, "4096");
            Assert.Equal(0, code);
            Assert.Equal("", err);
            using (var image = SKBitmap.Decode(large))
            {
                Assert.Equal(source.Width, image.Width);
                Assert.Equal(source.Height, image.Height);
                Assert.True(image.Width <= 4096 && image.Height <= 4096);
            }

            var small = Path.Combine(dir.FullName, "small.png");
            var again = Path.Combine(dir.FullName, "again.png");
            var first = Run(host, map, small, "256");
            var second = Run(host, map, again, "256");
            Assert.Equal(0, first.Code);
            Assert.Equal(0, second.Code);
            Assert.Equal(File.ReadAllBytes(small), File.ReadAllBytes(again));
            using (var image = SKBitmap.Decode(small))
            {
                Assert.True(image.Width <= 256 && image.Height <= 256);
                Assert.True(image.Width < source.Width || image.Height < source.Height);
            }

            var missing = Path.Combine(dir.FullName, "missing.png");
            var failed = Run(host, Fixtures.PathOf("AutoSave15.Map.Gbx"), missing, "128");
            Assert.Equal(1, failed.Code);
            Assert.False(File.Exists(missing));
            var lines = failed.Error.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.Single(lines);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public void Thumbnailer_DoesNotReferenceLzo()
    {
        var project = File.ReadAllText(Fixtures.RepoFile("src", "GbxThumbnailer", "GbxThumbnailer.csproj"));
        Assert.DoesNotContain("GBX.NET.LZO", project, StringComparison.Ordinal);
        var deps = File.ReadAllText(Path.Combine(
            Path.GetDirectoryName(Fixtures.BuiltHost("GbxThumbnailer", "gbx-thumbnailer"))!,
            "gbx-thumbnailer.deps.json"));
        Assert.DoesNotContain("GBX.NET.LZO", deps, StringComparison.Ordinal);
        Assert.DoesNotContain("NativeSharpLzo", deps, StringComparison.Ordinal);
    }

    private static void RunMagick(string input, string operation, string output)
    {
        var arguments = string.IsNullOrEmpty(output)
            ? $"{Quote(input)} {Quote(operation)}"
            : $"{Quote(input)} {operation} {Quote(output)}";
        var psi = new System.Diagnostics.ProcessStartInfo("magick", arguments)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        using var process = System.Diagnostics.Process.Start(psi)!;
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(30_000);
        Assert.True(process.ExitCode == 0, stderr);
        var written = string.IsNullOrEmpty(output) ? operation : output;
        Assert.True(File.Exists(written.Replace("png:", "", StringComparison.Ordinal)), written);
    }

    private static (int Code, string Output, string Error) Run(string host, string input, string output, string size)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(host, $"{Quote(input)} {Quote(output)} {size}")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        using var process = System.Diagnostics.Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(30_000);
        return (process.ExitCode, stdout, stderr);
    }

    private static string Quote(string value) => "\"" + value.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    private static double MagickNormalized(string left, string right)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(
            "magick",
            $"compare -metric AE {Quote(left)} {Quote(right)} null:")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        using var process = System.Diagnostics.Process.Start(psi)!;
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(30_000);
        var open = stderr.IndexOf('(');
        var close = stderr.IndexOf(')');
        Assert.True(open >= 0 && close > open, stderr);
        var token = stderr[(open + 1)..close];
        Assert.True(double.TryParse(token, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var normalized), stderr);
        return normalized;
    }
}
