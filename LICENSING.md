# Licensing

This project is **triple-licensed**. You may use it under any one of:

| Option | Text | SPDX id |
|---|---|---|
| Public domain dedication | [`LICENSE`](LICENSE) | `Unlicense` |
| Public domain dedication | [`LICENSE-CC0-1.0`](LICENSE-CC0-1.0) | `CC0-1.0` |
| GNU General Public License v3.0 or later | [`LICENSE-GPL-3.0-or-later`](LICENSE-GPL-3.0-or-later) | `GPL-3.0-or-later` |

`LICENSE` holds the Unlicense text on its own so that GitHub's license detector recognises
it; the other two texts sit beside it. Every source file carries the full grant:

```text
SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
```

## Why three licenses instead of one

`gbx-info` links [`GBX.NET.LZO`](https://github.com/BigBang1112/gbx-net), which is
**GPL-3.0-or-later** because it wraps minilzo (Oberhumer distributes LZO under the GPL).
A binary that contains both this code and GBX.NET.LZO is a combined work, so it can only
be distributed under a GPL-compatible license.

That is why the copyright holder — not a downstream user — grants the GPL option here.
A public-domain *dedication* on its own is not enough: once the holder dedicates the work,
they no longer hold the copyright needed to relicense it under the GPL, and GPLv3 §2(b)
forfeits downstream rights to modify a GPL work and add restrictions to it. By offering
`GPL-3.0-or-later` explicitly, the holder keeps granting the GPL rights that a combined
work needs.

Concretely:

* **`gbx-thumbnailer`** contains no GPL code. Take it under `Unlicense` or `CC0-1.0` and
  there is nothing to comply with beyond keeping the copyright notice.
* **`gbx-info`** links GBX.NET.LZO. Ship that binary under the `GPL-3.0-or-later` option,
  and pass on the source, the license text, and the notices in
  [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).

If you want `gbx-info` without any GPL dependency, build it with `-p:WithLzo=false`
(see [README](README.md#building-without-lzo)). The resulting binary links no GPL code
and can be distributed under `Unlicense` or `CC0-1.0`.

## Patent grant

The explicit patent grant and the GPLv3 §3 patent-licensing provisions come with the
`GPL-3.0-or-later` option. `Unlicense` and `CC0-1.0` make no patent grant of their own
(CC0 asks downstream users towaive patent claims against the licensor).

## Third-party code

The parts ported from `gbx-size-tree` are the author's own earlier work and are covered by
the same grant. All other third-party components keep their own licenses; see
[`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).
