namespace DolphinGbx.Core.Container;

public sealed record HeaderChunkInfo(uint ChunkId, string Name, long Bytes, bool Heavy, long FileOffset);
