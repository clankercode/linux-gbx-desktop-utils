// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using System.Collections;
using System.Reflection;
using GBX.NET.Attributes;

namespace DolphinGbx.Core.Dump;

/// <summary>
/// Reflection walk over a GBX.NET node graph. Children are produced by <see cref="BodyNode.Expand"/>.
/// </summary>
public static class NodeWalker
{
    public const int DepthCap = 8;
    public const int PageSize = 100;

    public static BodyNode Walk(object? root)
    {
        var seen = new Dictionary<object, string>(ReferenceEqualityComparer.Instance);
        return WalkValue(root, root is null ? "body" : root.GetType().Name, 0, seen, "body", null);
    }

    private static BodyNode WalkValue(
        object? value,
        string label,
        int depth,
        Dictionary<object, string> seen,
        string path,
        PropertyInfo? property)
    {
        if (value is null)
        {
            return BodyNode.Leaf($"{label}: null");
        }

        if (IsSecret(property, value, out var secret))
        {
            return BodyNode.Leaf($"{label}: {secret}");
        }

        if (value is byte[] bytes)
        {
            return BodyNode.Leaf($"{label}: {FormatBytes(bytes, property)}");
        }

        var type = value.GetType();
        if (IsLeafType(type))
        {
            return BodyNode.Leaf($"{label}: {value}");
        }

        if (depth >= DepthCap)
        {
            return BodyNode.Leaf($"{label}: {type.Name} (depth cap)");
        }

        if (!type.IsValueType)
        {
            if (seen.TryGetValue(value, out var previous))
            {
                return BodyNode.Leaf($"{label}: → already shown at {previous}");
            }

            seen[value] = path;
        }

        if (value is IList list)
        {
            return new BodyNode($"{label}: {type.Name} [{list.Count}]", list.Count > 0, () => Page(list, 0, depth, seen, path));
        }

        if (value is IEnumerable enumerable and not string)
        {
            return new BodyNode($"{label}: {type.Name}", true, () => Enumerate(enumerable, depth, seen, path));
        }

        return new BodyNode($"{label}: {type.Name}", true, () => Properties(value, depth, seen, path));
    }

    private static IReadOnlyList<BodyNode> Page(
        IList list,
        int offset,
        int depth,
        Dictionary<object, string> seen,
        string path)
    {
        var end = Math.Min(list.Count, offset + PageSize);
        var nodes = new List<BodyNode>(end - offset + 1);
        for (var i = offset; i < end; i++)
        {
            object? item;
            try
            {
                item = list[i];
            }
            catch (Exception ex)
            {
                nodes.Add(BodyNode.Leaf($"[{i}]: getter failed: {ex.GetType().Name}: {ex.Message}"));
                continue;
            }

            nodes.Add(WalkValue(item, $"[{i}]", depth + 1, seen, $"{path}[{i}]", null));
        }

        if (end < list.Count)
        {
            var remaining = list.Count - end;
            nodes.Add(new BodyNode(
                $"load more ({remaining} remaining)",
                true,
                () => Page(list, end, depth, seen, path)));
        }

        return nodes;
    }

    private static IReadOnlyList<BodyNode> Enumerate(
        IEnumerable enumerable,
        int depth,
        Dictionary<object, string> seen,
        string path)
    {
        var nodes = new List<BodyNode>();
        var index = 0;
        foreach (var item in enumerable)
        {
            if (index >= PageSize)
            {
                nodes.Add(BodyNode.Leaf("load more"));
                break;
            }

            nodes.Add(WalkValue(item, $"[{index}]", depth + 1, seen, $"{path}[{index}]", null));
            index++;
        }

        if (index == 0)
        {
            return [BodyNode.Leaf("(empty)")];
        }

        return nodes;
    }

    private static IReadOnlyList<BodyNode> Properties(
        object instance,
        int depth,
        Dictionary<object, string> seen,
        string path)
    {
        var nodes = new List<BodyNode>();
        foreach (var property in instance.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
                     .Where(property => property.GetIndexParameters().Length == 0 && property.GetMethod is { IsStatic: false })
                     .OrderBy(property => property.Name, StringComparer.Ordinal))
        {
            if (Skip(instance, property))
            {
                continue;
            }

            object? value;
            try
            {
                value = property.GetValue(instance);
            }
            catch (TargetInvocationException ex)
            {
                var inner = ex.InnerException ?? ex;
                nodes.Add(BodyNode.Leaf($"{property.Name}: getter failed: {inner.GetType().Name}: {inner.Message}"));
                continue;
            }
            catch (Exception ex)
            {
                nodes.Add(BodyNode.Leaf($"{property.Name}: getter failed: {ex.GetType().Name}: {ex.Message}"));
                continue;
            }

            nodes.Add(WalkValue(value, property.Name, depth + 1, seen, $"{path}.{property.Name}", property));
        }

        return nodes.Count == 0 ? [BodyNode.Leaf("(no fields)")] : nodes;
    }

    private static bool Skip(object instance, PropertyInfo property)
    {
        var name = property.Name;
        if (name is "LightmapCache" or "LightmapFrames" or "LightmapCacheSmall" or "ZoneGenealogy")
        {
            return true;
        }

        if (name == "Node" && property.DeclaringType?.Name.StartsWith("External", StringComparison.Ordinal) == true)
        {
            return true;
        }

        if (name == "Challenge" && TypeIs(instance, "CGameCtnReplayRecord"))
        {
            return true;
        }

        if (name == "SampleData" && TypeIs(instance, "CGameGhost"))
        {
            return true;
        }

        if (name is "EntList" or "Start" or "End" && TypeIs(instance, "CPlugEntRecordData"))
        {
            return true;
        }

        return false;
    }

    private static bool TypeIs(object instance, string typeName)
    {
        for (var type = instance.GetType(); type is not null; type = type.BaseType)
        {
            if (type.Name == typeName)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSecret(PropertyInfo? property, object value, out string text)
    {
        text = "";
        if (property is null)
        {
            return false;
        }

        if (property.Name == "Password")
        {
            text = value is string { Length: > 0 } ? "present" : "absent";
            return true;
        }

        if (property.Name == "HashedPassword")
        {
            text = value.ToString() is "00000000000000000000000000000000" or "" ? "absent" : "present";
            return true;
        }

        return false;
    }

    private static bool IsLeafType(Type type)
    {
        if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal))
        {
            return true;
        }

        return type.IsValueType && !typeof(IEnumerable).IsAssignableFrom(type);
    }

    private static string FormatBytes(byte[] data, PropertyInfo? property)
    {
        if (property?.GetCustomAttribute<JpegDataAttribute>() is not null)
        {
            return $"JPEG image, {data.Length} bytes";
        }

        if (property?.GetCustomAttribute<WebpDataAttribute>() is not null)
        {
            return $"WebP image, {data.Length} bytes";
        }

        if (property?.GetCustomAttribute<ZipDataAttribute>() is not null)
        {
            return $"ZIP archive, {data.Length} bytes";
        }

        var preview = Convert.ToHexString(data.AsSpan(0, Math.Min(16, data.Length)));
        return $"{data.Length} bytes {preview}";
    }
}
