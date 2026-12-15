// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
using System.Text;

namespace DolphinGbx.Core.Dump;

public static class TextRenderer
{
    public static string Render(GbxDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var builder = new StringBuilder();
        WriteSection(builder, document.Summary);
        WriteSection(builder, document.Container);
        builder.AppendLine("Header XML");
        builder.AppendLine(document.HeaderXml);
        builder.AppendLine();
        builder.AppendLine("Body");
        if (!string.IsNullOrEmpty(document.BodyBanner))
        {
            builder.AppendLine(document.BodyBanner);
        }

        WriteNode(builder, document.Body, 0);
        builder.AppendLine();
        WriteSection(builder, document.Chunks);
        WriteSection(builder, document.Embedded);
        return builder.ToString();
    }

    private static void WriteSection(StringBuilder builder, DocumentSection section)
    {
        builder.AppendLine(section.Title);
        if (!string.IsNullOrEmpty(section.Banner))
        {
            builder.AppendLine(section.Banner);
        }

        foreach (var row in section.Rows)
        {
            builder.Append(row.Key);
            builder.Append(": ");
            builder.AppendLine(row.Value);
        }

        builder.AppendLine();
    }

    private static void WriteNode(StringBuilder builder, BodyNode node, int depth)
    {
        builder.Append(' ', depth * 2);
        builder.AppendLine(node.Text);
        if (!node.HasChildren)
        {
            return;
        }

        foreach (var child in node.Expand())
        {
            WriteNode(builder, child, depth + 1);
        }
    }
}
