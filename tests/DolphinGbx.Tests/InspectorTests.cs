// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using System.Buffers.Binary;
using DolphinGbx.Core.Dump;
using DolphinGbx.Info;
using GBX.NET;
using GBX.NET.Engines.Game;

namespace DolphinGbx.Tests;

public class InspectorTests
{
    [Fact]
    public void MapText_ContainsIndependentHeaderFields_AndThumbnailChunkSize()
    {
        var path = Fixtures.PathOf("Unnamed2.Map.Gbx");
        var header = Gbx.ParseHeaderNode(path);
        var map = Assert.IsType<CGameCtnChallenge>(header);
        var text = TextRenderer.Render(GbxInspector.Inspect(path));

        Assert.Contains(map.MapName, text, StringComparison.Ordinal);
        Assert.Contains(map.MapUid, text, StringComparison.Ordinal);
        Assert.Contains(map.AuthorLogin!, text, StringComparison.Ordinal);
        Assert.DoesNotContain("   at ", text, StringComparison.Ordinal);

        var size = IndependentThumbnailChunkSize(File.ReadAllBytes(path));
        Assert.Contains("0x03043007", text, StringComparison.Ordinal);
        Assert.Contains($"size={size}", text, StringComparison.Ordinal);
        var embeddedEntries = 0;
        if (map.EmbeddedZipData is { Length: > 0 })
        {
            using var archive = map.OpenReadEmbeddedZipData();
            embeddedEntries = archive.Entries.Count;
        }

        Assert.Equal(0, embeddedEntries);
        Assert.Contains($"embedded count: {embeddedEntries}", text, StringComparison.Ordinal);
        var passwordPresence = string.IsNullOrEmpty(map.Password) ? "absent" : "present";
        Assert.Contains($"password: {passwordPresence}", text, StringComparison.Ordinal);
        Assert.Contains("hashed password: ", text, StringComparison.Ordinal);
        if (!string.IsNullOrEmpty(map.Password))
        {
            Assert.DoesNotContain(map.Password, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ItemAndReplay_ProducePartialTextWithoutThrowing()
    {
        foreach (var name in new[] { "test-item-1.Item.Gbx", "sample.Replay.Gbx" })
        {
            var path = Fixtures.PathOf(name);
            var document = GbxInspector.Inspect(path);
            var text = TextRenderer.Render(document);
            Assert.False(string.IsNullOrWhiteSpace(text));
            Assert.Contains("GBX", text, StringComparison.Ordinal);
            Assert.Contains("Container", text, StringComparison.Ordinal);
            Assert.DoesNotContain("   at ", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void MissingLzo_SaysBodyWasNotDecompressed()
    {
        var path = Fixtures.PathOf("Unnamed2.Map.Gbx");
        var bytes = File.ReadAllBytes(path);
        var previous = Gbx.LZO;
        lock (GbxInspector.ParseGate)
        {
            try
            {
                Gbx.LZO = null;
                var text = TextRenderer.Render(GbxInspector.Inspect(path, bytes));
                Assert.Contains(GbxInspector.BodyNotDecompressed, text, StringComparison.Ordinal);
                Assert.DoesNotContain("   at ", text, StringComparison.Ordinal);
            }
            finally
            {
                Gbx.LZO = previous;
            }
        }
    }

    [Fact]
    public void Filter_KeepsOnlyMatchingRows_AndCopyTextMatchesRenderer()
    {
        var document = GbxInspector.Inspect(Fixtures.PathOf("Unnamed2.Map.Gbx"));
        var view = DocumentViewModel.Load(Fixtures.PathOf("Unnamed2.Map.Gbx"));
        Assert.Equal(TextRenderer.Render(document), view.CopyText);
        Assert.Equal(TextRenderer.Render(view.Document), view.CopyText);

        var needle = document.Summary.Rows.First(row => row.Key == "uid").Value;
        Assert.False(string.IsNullOrEmpty(needle));
        view.Filter = needle;
        Assert.Contains(view.SummaryRows, row => row.Value.Contains(needle, StringComparison.Ordinal));
        Assert.All(view.SummaryRows, row => Assert.Contains(needle, row.Text, StringComparison.Ordinal));
        Assert.All(view.ContainerRows, row => Assert.Contains(needle, row.Text, StringComparison.Ordinal));

        var body = view.BodyRoots.Single();
        Assert.True(body.Children.Count <= 1 || !body.IsExpanded);
        body.IsExpanded = true;
        Assert.NotEmpty(body.Children);
        Assert.NotEqual("", body.Children[0].Text);
    }

    [Fact]
    public void InfoTextExe_PrintsTheSameDocument()
    {
        var host = Fixtures.BuiltHost("GbxInfo", "gbx-info");
        var path = Fixtures.PathOf("Unnamed2.Map.Gbx");
        var expected = TextRenderer.Render(GbxInspector.Inspect(path));
        var first = Run(host, "--text", path);
        var second = Run(host, "--text", path);
        Assert.Equal(0, first.Code);
        Assert.Equal(0, second.Code);
        Assert.Equal(expected, first.Output);
        Assert.Equal(first.Output, second.Output);
        Assert.Equal("", first.Error);
        Assert.DoesNotContain("   at ", first.Output, StringComparison.Ordinal);

        var header = Assert.IsType<CGameCtnChallenge>(Gbx.ParseHeaderNode(path));
        Assert.Contains(header.MapName, first.Output, StringComparison.Ordinal);
        Assert.Contains(header.MapUid, first.Output, StringComparison.Ordinal);
        Assert.Contains(header.AuthorLogin!, first.Output, StringComparison.Ordinal);
        Assert.Contains("0x03043007", first.Output, StringComparison.Ordinal);

        foreach (var name in new[] { "test-item-1.Item.Gbx", "sample.Replay.Gbx" })
        {
            var run = Run(host, "--text", Fixtures.PathOf(name));
            Assert.Equal(0, run.Code);
            Assert.False(string.IsNullOrWhiteSpace(run.Output));
            Assert.DoesNotContain("   at ", run.Output, StringComparison.Ordinal);
            Assert.DoesNotContain("   at ", run.Error, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void WindowSource_NamesTheRequiredControls()
    {
        var axaml = File.ReadAllText(Fixtures.RepoFile("src", "GbxInfo", "MainWindow.axaml"));
        Assert.Contains("Header=\"Summary\"", axaml, StringComparison.Ordinal);
        Assert.Contains("Header=\"Container\"", axaml, StringComparison.Ordinal);
        Assert.Contains("Header=\"Header XML\"", axaml, StringComparison.Ordinal);
        Assert.Contains("Header=\"Body tree\"", axaml, StringComparison.Ordinal);
        Assert.Contains("Header=\"Embedded\"", axaml, StringComparison.Ordinal);
        Assert.Contains("x:Name=\"FilterBox\"", axaml, StringComparison.Ordinal);
        Assert.Contains("Copy as text", axaml, StringComparison.Ordinal);
        Assert.Contains("SummaryThumbnail", axaml, StringComparison.Ordinal);
    }

    private static int IndependentThumbnailChunkSize(byte[] file)
    {
        var userDataSize = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(13, 4));
        var cursor = 17;
        var count = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(cursor, 4));
        cursor += 4;
        uint[] ids = new uint[count];
        int[] sizes = new int[count];
        for (var i = 0; i < count; i++)
        {
            ids[i] = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(cursor, 4));
            var raw = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(cursor + 4, 4));
            sizes[i] = (int)(raw & ~0x80000000);
            cursor += 8;
        }

        for (var i = 0; i < count; i++)
        {
            if (ids[i] == 0x03043007)
            {
                return sizes[i];
            }
        }

        throw new InvalidDataException("fixture has no thumbnail chunk");
    }

    private static (int Code, string Output, string Error) Run(string host, string mode, string path)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(host, $"{mode} \"{path}\"")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        using var process = System.Diagnostics.Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(60_000);
        return (process.ExitCode, stdout, stderr);
    }
}
