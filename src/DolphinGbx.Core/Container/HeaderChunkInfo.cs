// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
namespace DolphinGbx.Core.Container;

public sealed record HeaderChunkInfo(uint ChunkId, string Name, long Bytes, bool Heavy, long FileOffset);
