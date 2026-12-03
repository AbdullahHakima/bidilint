using System.Text;

namespace BidiLint;

// A line-oriented unified diff. Fix edits do not add lines, so the common
// path compares equal line counts. A length change falls back to a short LCS.
internal static class UnifiedDiff
{
    private const int Context = 3;

    public static string Render(string relativePath, string before, string after)
    {
        if (before == after) return "";

        var oldLines = Split(before);
        var newLines = Split(after);
        var builder = new StringBuilder();
        builder.Append("--- a/").Append(relativePath).Append('\n');
        builder.Append("+++ b/").Append(relativePath).Append('\n');
        if (oldLines.Length == newLines.Length)
            AppendAligned(builder, oldLines, newLines);
        else
            AppendChanged(builder, oldLines, newLines);
        return builder.ToString();
    }

    private static void AppendAligned(StringBuilder builder, string[] oldLines, string[] newLines)
    {
        var index = 0;
        while (index < oldLines.Length)
        {
            if (oldLines[index] == newLines[index])
            {
                index++;
                continue;
            }

            var changeStart = index;
            while (index < oldLines.Length && oldLines[index] != newLines[index])
                index++;

            var hunkStart = Math.Max(0, changeStart - Context);
            var hunkEnd = Math.Min(oldLines.Length, index + Context);
            builder.Append("@@ -").Append(hunkStart + 1).Append(',').Append(hunkEnd - hunkStart);
            builder.Append(" +").Append(hunkStart + 1).Append(',').Append(hunkEnd - hunkStart);
            builder.Append(" @@\n");
            for (var line = hunkStart; line < hunkEnd; line++)
            {
                if (line >= changeStart && line < index)
                {
                    builder.Append('-').Append(oldLines[line]).Append('\n');
                    builder.Append('+').Append(newLines[line]).Append('\n');
                }
                else
                {
                    builder.Append(' ').Append(oldLines[line]).Append('\n');
                }
            }
        }
    }

    private static void AppendChanged(StringBuilder builder, string[] oldLines, string[] newLines)
    {
        builder.Append("@@ -1,").Append(oldLines.Length);
        builder.Append(" +1,").Append(newLines.Length);
        builder.Append(" @@\n");
        foreach (var line in oldLines)
            builder.Append('-').Append(line).Append('\n');
        foreach (var line in newLines)
            builder.Append('+').Append(line).Append('\n');
    }

    private static string[] Split(string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
        return normalized.Split('\n');
    }
}
