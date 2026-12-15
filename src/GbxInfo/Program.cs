// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using Avalonia;
using DolphinGbx.Core.Dump;
using GBX.NET;
using GBX.NET.ZLib;
#if WITHLZO
using GBX.NET.LZO;
#endif

namespace DolphinGbx.Info;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
#if WITHLZO
            Gbx.LZO ??= new Lzo();
#endif
            Gbx.ZLib = new ZLib();
            if (args.Length >= 1 && args[0] == "--text")
            {
                if (args.Length < 2)
                {
                    Console.Error.WriteLine("usage: gbx-info --text <file>");
                    return 1;
                }

                Console.Write(RenderFile(args[1]));
                return 0;
            }

            if (args.Length < 1 || args[0].StartsWith('-'))
            {
                Console.Error.WriteLine("usage: gbx-info <file>");
                return 1;
            }

            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    public static string RenderFile(string path) => TextRenderer.Render(GbxInspector.Inspect(path));

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
