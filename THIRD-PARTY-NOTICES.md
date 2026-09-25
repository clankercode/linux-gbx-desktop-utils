# Third-party notices

| Package | License | Use |
|---|---|---|
| [GBX.NET](https://github.com/BigBang1112/gbx-net) | MIT | Gbx header and body parsing |
| [GBX.NET.LZO](https://github.com/BigBang1112/gbx-net) | **GPL-3.0-or-later** | LZO1x body decompression in `gbx-info` — the reason this project is GPL |
| [GBX.NET.ZLib](https://github.com/BigBang1112/gbx-net) | MIT | zlib codec registered by `gbx-info` |
| [NativeSharpLzo](https://github.com/BigBang1112/NativeSharpLzo) | MIT | native LZO behind GBX.NET.LZO |
| [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp) | Six Labors Split License (OSS exception applies to this GPL project) | vertical flip, shrink-only resize, PNG encode |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | MIT | `gbx-info` window |
| [TmEssentials](https://github.com/BigBang1112/tm-essentials) | MIT | time and ident value types, via GBX.NET |

`GbxContainerReader`, `ThumbnailChunkReader`, and `JpegProbe` are ported from `gbx-size-tree` (GPL-3.0-or-later, same author). The thumbnail reader's strict trailing-bytes check is relaxed. The summary field list follows that project's map metadata snapshot.
