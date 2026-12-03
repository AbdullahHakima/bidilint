namespace BidiLint;

// Shape of the whitespace, not the words. Empty values stay on EmptyValue.
// A normal translation with the same leading, trailing, newline, and
// repeated-space shape is quiet.
internal static class WhitespaceDriftRule
{
    public readonly record struct Drift(string Message, int Start, int Length);

    public static Drift? Find(string baseValue, string targetValue, string baseCulture)
    {
        if (string.IsNullOrWhiteSpace(baseValue) || string.IsNullOrWhiteSpace(targetValue))
            return null;

        var reasons = new List<string>();
        int? start = null;
        int? length = null;

        var baseLeading = Edge(baseValue, leading: true);
        var targetLeading = Edge(targetValue, leading: true);
        if (!string.Equals(baseLeading, targetLeading, StringComparison.Ordinal))
        {
            reasons.Add("leading whitespace differs");
            start = 0;
            length = Math.Max(targetLeading.Length, 1);
        }

        var baseTrailing = Edge(baseValue, leading: false);
        var targetTrailing = Edge(targetValue, leading: false);
        if (!string.Equals(baseTrailing, targetTrailing, StringComparison.Ordinal))
        {
            reasons.Add("trailing whitespace differs");
            start ??= Math.Max(0, targetValue.Length - Math.Max(targetTrailing.Length, 1));
            length ??= Math.Max(targetTrailing.Length, 1);
        }

        var baseNewlines = NewlineCount(baseValue);
        var targetNewlines = NewlineCount(targetValue);
        if (baseNewlines != targetNewlines)
        {
            reasons.Add($"newline count differs (expected {baseNewlines}, found {targetNewlines})");
            start ??= 0;
            length ??= targetValue.Length;
        }

        if (HasRepeatedSpace(baseValue) != HasRepeatedSpace(targetValue))
        {
            reasons.Add("repeated spaces differ");
            start ??= IndexOfRepeatedSpace(targetValue);
            length ??= 2;
        }

        if (reasons.Count == 0) return null;

        var spanStart = Math.Clamp(start ?? 0, 0, targetValue.Length);
        var spanLength = Math.Clamp(length ?? targetValue.Length, 0, targetValue.Length - spanStart);
        if (spanLength == 0) spanLength = Math.Max(0, targetValue.Length - spanStart);
        return new Drift(
            $"Whitespace differs from {baseCulture}: {string.Join("; ", reasons)}.",
            spanStart,
            spanLength);
    }

    private static string Edge(string value, bool leading)
    {
        var count = 0;
        if (leading)
        {
            while (count < value.Length && char.IsWhiteSpace(value[count])) count++;
            return value[..count];
        }

        var index = value.Length - 1;
        while (index >= 0 && char.IsWhiteSpace(value[index])) index--;
        return value[(index + 1)..];
    }

    private static int NewlineCount(string value)
    {
        var count = 0;
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '\n' && value[i] != '\r') continue;
            count++;
            if (value[i] == '\r' && i + 1 < value.Length && value[i + 1] == '\n') i++;
        }

        return count;
    }

    private static bool HasRepeatedSpace(string value) => IndexOfRepeatedSpace(value) >= 0;

    private static int IndexOfRepeatedSpace(string value)
    {
        for (var i = 0; i + 1 < value.Length; i++)
        {
            if (value[i] == ' ' && value[i + 1] == ' ') return i;
        }

        return -1;
    }
}
