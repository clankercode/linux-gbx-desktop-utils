# linux-gbx-desktop-utils

Desktop utilities for Trackmania / ShootMania / ManiaPlanet **GameBox** (`.Gbx`) files on Linux.

| Tool | What it does |
|---|---|
| `gbx-thumbnailer` | freedesktop thumbnailer that gives **Dolphin / DolphinEm** (and any other KDE app that honours the thumbnailer spec) a preview image for `.Map.Gbx` maps |
| `gbx-info` | GbxDump-style inspector: summary, container layout, header XML, body tree, embedded chunks — as a window or as text |

Neither tool needs root, and neither touches your Trackmania installation.

> The project used to live as `dolphin-gbx`. The binaries, the mime types, and the desktop
> entry are unchanged; only the repository moved.

## Requirements

* Linux with a freedesktop.org-compatible desktop (KDE Plasma, GNOME, Xfce, …)
* .NET 10 runtime, **only** if you build from source — the published binaries are
  self-contained
* `libfontconfig1` at runtime (pulled in by the bundled Skia build)

## Install

```sh
git clone git@github.com:clankercode/linux-gbx-desktop-utils.git
cd linux-gbx-desktop-utils
just install
```

That publishes two single-file binaries and installs:

| Path | Role |
|---|---|
| `~/.local/bin/gbx-thumbnailer` | freedesktop thumbnailer |
| `~/.local/bin/gbx-info` | inspector |
| `~/.local/share/mime/packages/gbx.xml` | mime types |
| `~/.local/share/thumbnailers/gbx.thumbnailer` | thumbnailer registration |
| `~/.local/share/applications/gbx-info.desktop` | default opener for `.Gbx` files |

`just uninstall` removes all of them and refreshes the mime and desktop databases.

> **Restart Dolphin after installing.** Each Dolphin process caches its thumbnailer list at
> startup, so an already-open window will not pick up the new thumbnailer.

## Using it

### Thumbnails in Dolphin

Nothing to configure. Once the thumbnailer is registered, Dolphin shows a preview for
`.Map.Gbx` files:

1. Open Dolphin and navigate to a folder with maps.
2. Switch to icon view (the thumbnails appear on the icons themselves).
3. If the preview is missing, press <kbd>F5</kbd> to reload — Dolphin caches thumbnails
   per file, and a map that was visited before the thumbnailer existed stays blank.

The thumbnailer reads the JPEG embedded in the map header (chunk `0x03043007`), flips it
upright, and writes a PNG that fits inside the requested square without upscaling. Maps
without an embedded thumbnail simply get no preview — the thumbnailer exits `1` with a
single line on stderr and writes no file.

### Inspecting a Gbx

```sh
gbx-info map.Map.Gbx        # opens the inspector window
gbx-info --text map.Map.Gbx # prints the same document to stdout
```

The inspector shows a **Summary** (name, uid, author, times, laps, mode, block/item counts),
the **Container** layout, the raw **Header XML**, the **Body** tree, and any **Embedded**
chunks, with a filter box and a *Copy as text* button. Item and replay files print a
partial document.

Double-clicking a `.Gbx` file in Dolphin opens `gbx-info`, because the desktop entry
claims both `application/x-gbx` and `application/x-gbx-map`.

## Mime types

Registered from `~/.local/share/mime/packages/gbx.xml`:

| Mime type | Globs | Magic |
|---|---|---|
| `application/x-gbx` | `*.gbx`, `*.Gbx` | `GBX` at offset 0 |
| `application/x-gbx-map` | `*.Map.Gbx`, `*.map.gbx` | — (sub-class of `application/x-gbx`) |

The thumbnailer is registered for `application/x-gbx-map` only, so plain item and replay
files are left alone.

## Building from source

```sh
just build          # dotnet build -m:2
just test           # xUnit v3 suite
just publish        # self-contained single-file binaries into artifacts/
just install        # publish + install into ~/.local
just verify-preview /path/to/file.Map.Gbx   # headless KIO preview check
just clean
```

Requirements: .NET 10 SDK, `just`, and ImageMagick's `magick`/`compare` for the test suite.

### Portable binaries

A self-contained build still links against the **build host's glibc and libstdc++**. Build
on Ubuntu 26.04 and the binary demands `GLIBC_2.41`, which does not exist on Debian 12,
Ubuntu 22.04, or RHEL. The container build pins an old toolchain instead:

```sh
just publish-portable   # Ubuntu 18.04 image -> GLIBC_2.27 baseline
just install-portable   # build in the container and install the result
just publish-musl       # musl build for Alpine
```

| Build | Baseline | Runs on |
|---|---|---|
| `publish-portable` | `GLIBC_2.27`, `GLIBCXX_3.4.22` | Ubuntu 18.04+, Debian 9+, RHEL 8+, Fedora, Arch |
| `publish-musl` | musl 1.2 | Alpine 3.13+ and other musl distros (`apk add libstdc++ libgcc`) |
| `publish` (host build) | whatever the host has | that host and newer |

#### Why there is no fully static binary

Three things stand in the way, and none of them is a configuration flag:

1. **The .NET runtime.** `linux-musl-x64` publishes a *dynamically* linked binary
   (`interpreter /lib/ld-musl-x86_64.so.1`), not a static one. NativeAOT removes the
   runtime, but then…
2. **Skia is C++.** `libSkiaSharp.so` needs the target's `libstdc++.so.6` and
   `libgcc_s.so.1`. A static build would mean rebuilding Skia from source as a static
   archive and linking it into the executable — a large project, not a flag.
3. **Avalonia.** `gbx-info`'s window has no supported NativeAOT path, and it pulls in the
   X11/Wayland client libraries.

So the practical floor is: self-contained single file, built against the oldest glibc you
care about. That covers every currently supported distribution except musl-based ones,
which get their own build.

### Building without LZO

`gbx-info` decompresses Gbx bodies with
[GBX.NET.LZO](https://github.com/BigBang1112/gbx-net), which is GPL-3.0-or-later. If you
want a binary that links no GPL code at all:

```sh
just publish-nolzo
```

The resulting `gbx-info` parses headers, containers, and embedded chunks, and reports
`body was not decompressed` instead of inflating bodies. `gbx-thumbnailer` never links LZO
in the first place — it only reads the uncompressed map header.

## Layout

```
src/DolphinGbx.Core/   container reader, thumbnail extractor, Gbx inspector
src/GbxThumbnailer/    the freedesktop thumbnailer executable
src/GbxInfo/           the Avalonia inspector executable
tests/                 xUnit v3 tests, with committed .Gbx fixtures
packaging/             mime types, thumbnailer registration, desktop entry
```

## License

This project is offered under a **choice of three licenses** — pick whichever suits you:

* [`Unlicense`](LICENSE) — public domain dedication
* [`CC0-1.0`](LICENSE-CC0-1.0) — public domain dedication
* [`GPL-3.0-or-later`](LICENSE-GPL-3.0-or-later)

The GPL option exists because `gbx-info` links GBX.NET.LZO, which is GPL-3.0-or-later; a
binary combining the two must be distributed under the GPL. `gbx-thumbnailer` links no GPL
code and can be taken under the public-domain options with nothing to comply with beyond
keeping the copyright notice.

See [`LICENSING.md`](LICENSING.md) for the details and
[`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) for the dependency licenses.
