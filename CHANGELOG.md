# Changelog

## [0.2.0] - 2026-12-16

- Added `just publish-portable`: an Ubuntu 18.04 container build that yields binaries with a
  GLIBC_2.27 / GLIBCXX_3.4.22 baseline, so they run on Ubuntu 18.04+, Debian 9+, RHEL 8+,
  Fedora and Arch instead of only on the build host's glibc.
- Added `just publish-musl` for Alpine and other musl distros, and `just install-portable`.
- Replaced SixLabors.ImageSharp 3.1.12 with SkiaSharp 2.88.9 for thumbnail rendering.
  ImageSharp 3.1.12 carries known advisories (NU1902/NU1903) that failed the build, and its
  split license did not sit cleanly next to a public-domain dedication.
- Multi-licensed the project: `Unlicense` OR `CC0-1.0` OR `GPL-3.0-or-later`, with SPDX
  headers on every source file. See `LICENSING.md`.
- Added `just publish-nolzo`: builds `gbx-info` without GBX.NET.LZO, so the binary links
  no GPL code and reports `body was not decompressed` instead of inflating bodies.
- Moved the repository to `clankercode/linux-gbx-desktop-utils`.

## [0.1.0] - 2026-09-25

- `gbx-thumbnailer` writes an upright, shrink-only PNG from a `.Map.Gbx` header JPEG.
- `gbx-info` opens an Avalonia inspector and prints the same document with `--text`.
- User-level mime types `application/x-gbx` and `application/x-gbx-map`, plus a freedesktop thumbnailer and desktop file.
