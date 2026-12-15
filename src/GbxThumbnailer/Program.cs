// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using DolphinGbx.Core.Thumbnail;

namespace DolphinGbx.Thumbnailer;

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length != 3 || !int.TryParse(args[2], out var size) || size <= 0)
            {
                Console.Error.WriteLine("usage: gbx-thumbnailer <in> <out.png> <size>");
                return 1;
            }

            var png = ThumbnailExtractor.TryRenderPng(args[0], size);
            if (png is null)
            {
                Console.Error.WriteLine("no thumbnail");
                return 1;
            }

            File.WriteAllBytes(args[1], png);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }
}
