# Third-party notices

This project is dual-licensed for its own code — see [`LICENSING.md`](LICENSING.md). The
components below keep their own licenses.

| Package | License | Use |
|---|---|---|
| [GBX.NET](https://github.com/BigBang1112/gbx-net) | MIT | Gbx header and body parsing |
| [GBX.NET.ZLib](https://github.com/BigBang1112/gbx-net) | MIT | zlib codec registered by `gbx-info` |
| [GBX.NET.LZO](https://github.com/BigBang1112/gbx-net) | **GPL-3.0-or-later** | LZO1x body decompression in `gbx-info` — the reason the GPL option exists. Not referenced by `gbx-thumbnailer`; can be dropped with `-p:WithLzo=false`. |
| [NativeSharpLzo](https://github.com/BigBang1112/NativeSharpLzo) | MIT | native LZO behind GBX.NET.LZO |
| [SkiaSharp](https://github.com/mono/SkiaSharp) | MIT | JPEG decode, vertical flip, shrink-only resize, PNG encode |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | MIT | `gbx-info` window |
| [TmEssentials](https://github.com/BigBang1112/tm-essentials) | MIT | time and ident value types, via GBX.NET |

Notes:

* SkiaSharp is pinned to `2.88.9`, the version Avalonia.Skia brings in, so the managed
  assembly and the native `libSkiaSharp.so` can never disagree. The bundled Skia build
  carries BSD-licensed libjpeg-turbo and libpng.
* `GbxContainerReader`, `ThumbnailChunkReader`, and `JpegProbe` are ported from
  `gbx-size-tree` (GPL-3.0-or-later, same author, so the same multi-license grant applies).
  The thumbnail reader's strict trailing-bytes check is relaxed. The summary field list
  follows that project's map metadata snapshot.
* The previous release used SixLabors.ImageSharp 3.1.12. It was dropped because it carries
  known advisories (NU1902/NU1903) and because its split license grants Apache-2.0 only to
  consumers whose own project is under an open-source license — an awkward fit for a
  public-domain dedication.
