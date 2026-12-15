// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
namespace DolphinGbx.Core.Dump;

public sealed record DumpRow(string Key, string Value)
{
    public string Text => $"{Key} {Value}";
}

public sealed class DocumentSection
{
    public required string Title { get; init; }

    public string? Banner { get; init; }

    public required IReadOnlyList<DumpRow> Rows { get; init; }
}

/// <summary>
/// One body-tree node. Children are built on <see cref="Expand"/> so a window can defer the walk.
/// </summary>
public sealed class BodyNode
{
    private readonly Func<IReadOnlyList<BodyNode>>? _expand;
    private IReadOnlyList<BodyNode>? _children;

    public BodyNode(string text, bool hasChildren, Func<IReadOnlyList<BodyNode>>? expand)
    {
        Text = text;
        HasChildren = hasChildren;
        _expand = expand;
    }

    public string Text { get; }

    public bool HasChildren { get; }

    public IReadOnlyList<BodyNode> Expand()
    {
        if (_children is not null)
        {
            return _children;
        }

        _children = _expand?.Invoke() ?? [];
        return _children;
    }

    public static BodyNode Leaf(string text) => new(text, false, null);
}

public sealed class GbxDocument
{
    public required string FilePath { get; init; }

    public byte[]? ThumbnailPng { get; init; }

    public required DocumentSection Summary { get; init; }

    public required DocumentSection Container { get; init; }

    public required string HeaderXml { get; init; }

    public string? BodyBanner { get; init; }

    public required BodyNode Body { get; init; }

    public required DocumentSection Chunks { get; init; }

    public required DocumentSection Embedded { get; init; }
}
