using System.Text;

namespace BidiLint;

// ASCII comma, question mark, and semicolon next to Arabic letters are the
// usual "this was typed on an English keyboard" defect. Digit grouping and
// URL tokens are left alone.
internal static class ArabicPunctuationAnalyzer
{
    public static IReadOnlyList<ValueFinding> Analyze(string value, ContentMask content)
    {
        var findings = new List<ValueFinding>();
        for (var index = 0; index < value.Length; index++)
        {
            if (content.IsMasked(index)) continue;

            var mark = value[index];
            if (mark is not (',' or '?' or ';')) continue;
            if (IsDigitGrouped(value, content, index) || IsInsideUrl(value, content, index))
                continue;
            if (!TouchesArabicLetter(value, content, index)) continue;

            var (name, replacement) = mark switch
            {
                ',' => ("comma", "Arabic comma U+060C"),
                '?' => ("question mark", "Arabic question mark U+061F"),
                _ => ("semicolon", "Arabic semicolon U+061B"),
            };
            findings.Add(new ValueFinding(
                DiagnosticCodes.ArabicPunctuation,
                DiagnosticSeverity.Warning,
                $"ASCII {name} is next to Arabic text. Use the {replacement}.",
                index,
                1));
        }

        return findings;
    }

    private static bool IsDigitGrouped(string value, ContentMask content, int index) =>
        IsDigit(value, content, index, -1) && IsDigit(value, content, index, 1);

    private static bool IsDigit(string value, ContentMask content, int index, int direction)
    {
        var cursor = index + direction;
        if (cursor < 0 || cursor >= value.Length || content.IsMasked(cursor)) return false;
        return Rune.DecodeFromUtf16(value.AsSpan(cursor), out var rune, out _) ==
            System.Buffers.OperationStatus.Done &&
            Rune.IsDigit(rune);
    }

    private static bool IsInsideUrl(string value, ContentMask content, int index)
    {
        var start = index;
        while (start > 0 && !char.IsWhiteSpace(value[start - 1]) && !content.IsMasked(start - 1))
            start--;

        var end = index;
        while (end + 1 < value.Length &&
               !char.IsWhiteSpace(value[end + 1]) &&
               !content.IsMasked(end + 1))
        {
            end++;
        }

        return value.AsSpan(start, end - start + 1).Contains("://", StringComparison.Ordinal);
    }

    private static bool TouchesArabicLetter(string value, ContentMask content, int index) =>
        IsArabicLetter(Neighbor(value, content, index, -1)) ||
        IsArabicLetter(Neighbor(value, content, index, 1));

    private static Rune? Neighbor(string value, ContentMask content, int index, int direction)
    {
        var cursor = index + direction;
        while (cursor >= 0 && cursor < value.Length)
        {
            if (content.IsMasked(cursor) || char.IsWhiteSpace(value[cursor]))
            {
                cursor += direction;
                continue;
            }

            if (!TryDecodeAt(value, cursor, direction, out var rune)) return null;
            return rune;
        }

        return null;
    }

    private static bool TryDecodeAt(string value, int index, int direction, out Rune rune)
    {
        var start = index;
        if (direction < 0 &&
            index > 0 &&
            char.IsLowSurrogate(value[index]) &&
            char.IsHighSurrogate(value[index - 1]))
        {
            start = index - 1;
        }

        return Rune.DecodeFromUtf16(value.AsSpan(start), out rune, out _) ==
            System.Buffers.OperationStatus.Done;
    }

    private static bool IsArabicLetter(Rune? rune) =>
        rune is { } value &&
        Rune.IsLetter(value) &&
        UnicodeInfo.GetScript(value) == UnicodeScript.Arabic;
}
