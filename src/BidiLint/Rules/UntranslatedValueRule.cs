namespace BidiLint;

// A copied source string. Placeholder-only and punctuation-only values are
// skipped, because "{0}" and "100%" are often identical on purpose. An allow
// list on the rule names whole values that may stay in the source language.
internal static class UntranslatedValueRule
{
    public static bool IsUntranslated(
        string baseValue,
        string targetValue,
        LintConfig config,
        LocaleFormat format,
        PlaceholderDialect dialect)
    {
        if (!string.Equals(baseValue, targetValue, StringComparison.Ordinal)) return false;
        if (string.IsNullOrWhiteSpace(targetValue)) return false;
        if (config.Rules.TryGetValue(DiagnosticCodes.UntranslatedValue, out var rule))
        {
            foreach (var term in rule.Allow)
            {
                if (string.Equals(term, targetValue, StringComparison.Ordinal)) return false;
            }
        }

        return HasLetterOutsidePlaceholders(targetValue, format, dialect);
    }

    // Placeholder names such as %s and {{name}} are not prose. Letters that
    // remain after those tokens are removed are the copied sentence.
    private static bool HasLetterOutsidePlaceholders(
        string value,
        LocaleFormat format,
        PlaceholderDialect dialect)
    {
        var message = PlaceholderParser.Parse(value, format, dialect);
        if (message.Tokens.Count == 0) return value.Any(char.IsLetter);

        var hidden = new bool[value.Length];
        Mark(message.Tokens, hidden);
        for (var i = 0; i < value.Length; i++)
        {
            if (!hidden[i] && char.IsLetter(value[i])) return true;
        }

        return false;
    }

    private static void Mark(IReadOnlyList<PlaceholderToken> tokens, bool[] hidden)
    {
        foreach (var token in tokens)
        {
            var start = Math.Clamp(token.Start, 0, hidden.Length);
            var end = Math.Clamp(token.Start + token.Length, start, hidden.Length);
            for (var i = start; i < end; i++)
                hidden[i] = true;

            if (token.Branches is null) continue;
            foreach (var branch in token.Branches)
                Mark(branch.Tokens, hidden);
        }
    }
}
