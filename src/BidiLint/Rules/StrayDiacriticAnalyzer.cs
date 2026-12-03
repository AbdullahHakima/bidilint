using System.Text;

namespace BidiLint;

// A haraka belongs on the Arabic letter it vocalizes. A mark at the start of
// a value, after a space, or after a non-letter is a stray diacritic.
internal static class StrayDiacriticAnalyzer
{
    public static bool MightContain(string value)
    {
        foreach (var scalar in UnicodeScalars.Enumerate(value))
        {
            if (IsDiacritic(scalar.Value)) return true;
        }

        return false;
    }

    public static IReadOnlyList<ValueFinding> Analyze(string value, ContentMask content)
    {
        var findings = new List<ValueFinding>();
        var index = 0;
        while (index < value.Length)
        {
            if (content.IsMasked(index) ||
                Rune.DecodeFromUtf16(value.AsSpan(index), out var rune, out var consumed) !=
                System.Buffers.OperationStatus.Done)
            {
                index++;
                continue;
            }

            if (IsDiacritic(rune) && !HasArabicBase(value, content, index))
            {
                findings.Add(new ValueFinding(
                    DiagnosticCodes.StrayDiacritic,
                    DiagnosticSeverity.Warning,
                    $"Arabic diacritic U+{rune.Value:X4} does not follow an Arabic letter. Attach it to the letter it vocalizes, or remove it.",
                    index,
                    consumed));
            }

            index += consumed == 0 ? 1 : consumed;
        }

        return findings;
    }

    private static bool HasArabicBase(string value, ContentMask content, int index)
    {
        var cursor = index - 1;
        while (cursor >= 0)
        {
            if (content.IsMasked(cursor))
            {
                cursor--;
                continue;
            }

            var start = cursor;
            if (cursor > 0 &&
                char.IsLowSurrogate(value[cursor]) &&
                char.IsHighSurrogate(value[cursor - 1]))
            {
                start = cursor - 1;
            }

            if (Rune.DecodeFromUtf16(value.AsSpan(start), out var rune, out _) !=
                System.Buffers.OperationStatus.Done)
            {
                return false;
            }

            if (IsDiacritic(rune))
            {
                cursor = start - 1;
                continue;
            }

            return Rune.IsLetter(rune) && UnicodeInfo.GetScript(rune) == UnicodeScript.Arabic;
        }

        return false;
    }

    private static bool IsDiacritic(Rune rune) =>
        rune.Value is (>= 0x064B and <= 0x065F) or 0x0670;
}
