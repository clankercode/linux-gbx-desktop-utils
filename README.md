# dolphin-gbx

User-level Dolphin thumbnails for Trackmania `.Map.Gbx` files, and a GbxDump-style inspector for any `.Gbx`.

Licensed under **GPL-3.0-or-later** (see `LICENSE`). The viewer links GBX.NET.LZO, which is GPL-3.0-or-later.

## Install

```sh
just install
```

That publishes single-file binaries and installs:

| Path | Role |
|---|---|
| `~/.local/bin/gbx-thumbnailer` | freedesktop thumbnailer |
| `~/.local/bin/gbx-info` | inspector |
| `~/.local/share/mime/packages/gbx.xml` | mime types |
| `~/.local/share/thumbnailers/gbx.thumbnailer` | thumbnailer registration |
| `~/.local/share/applications/gbx-info.desktop` | default opener for maps |

`just uninstall` removes those files and refreshes the mime and desktop databases.

Restart Dolphin after install or uninstall. Each Dolphin process caches its thumbnailer list at startup, so an already-open window will not pick up the new thumbnailer.

## Commands

```sh
gbx-thumbnailer <in.Map.Gbx> <out.png> <size>
gbx-info <file.Gbx>
gbx-info --text <file.Gbx>
```

`gbx-thumbnailer` reads the uncompressed header JPEG (chunk `0x03043007`), flips it upright, and writes a PNG that fits in `size`×`size` without upscaling. It exits 1 with one stderr line when the file has no thumbnail.

`gbx-info` opens a window with Summary, Container, Header XML, Body tree, and Embedded tabs, a filter box, and Copy as text. `gbx-info --text` prints that same document. Item and replay files print a partial document. If body decompression is unavailable, the text says the body was not decompressed.

## Mime types

- `application/x-gbx` — `*.gbx`, magic `GBX` at offset 0
- `application/x-gbx-map` — `*.Map.Gbx`, subclass of `application/x-gbx`

The thumbnailer is registered for `application/x-gbx-map`. `gbx-info.desktop` claims both types and is the default handler for `application/x-gbx-map`.

## Build

```sh
just build
just test
just publish
just verify-preview /path/to/file.Map.Gbx
just clean
```

.NET 10, GBX.NET 2.4.4, xUnit v3. Builds use at most two threads. NativeAOT is not used.
