// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
namespace DolphinGbx.Core.Container;

/// <summary>
/// Byte-level GBX container layout, read without GBX.NET node parsing.
/// </summary>
public sealed record GbxFileLayout(
    short Version,
    char Format,
    char RefTableCompression,
    char BodyCompression,
    uint ClassId,
    long UserDataOffset,
    int UserDataSize,
    IReadOnlyList<HeaderChunkInfo> HeaderChunks,
    int NumNodes,
    int NumExternalNodes,
    long RefTableOffset,
    long RefTableSize,
    long BodyOffset,
    int? BodyUncompressedSize,
    int? BodyCompressedSize);
