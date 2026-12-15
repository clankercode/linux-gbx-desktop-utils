// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using System.Runtime.CompilerServices;
using GBX.NET;
using GBX.NET.LZO;
using GBX.NET.ZLib;

namespace DolphinGbx.Tests;

internal static class CodecSetup
{
    [ModuleInitializer]
    internal static void Init()
    {
        Gbx.LZO ??= new Lzo();
        Gbx.ZLib = new ZLib();
    }
}
