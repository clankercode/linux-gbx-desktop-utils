// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
namespace DolphinGbx.Core.Dump;

public static class DocumentFilter
{
    public static IReadOnlyList<DumpRow> MatchingRows(IReadOnlyList<DumpRow> rows, string? query)
    {
        if (string.IsNullOrEmpty(query))
        {
            return rows;
        }

        return rows.Where(row => row.Text.Contains(query, StringComparison.Ordinal)).ToArray();
    }

    public static IReadOnlyList<string> MatchingLines(string? text, string? query)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (string.IsNullOrEmpty(query))
        {
            return lines;
        }

        return lines.Where(line => line.Contains(query, StringComparison.Ordinal)).ToArray();
    }
}
