namespace BidiLint;

internal readonly record struct PluralCategoryFinding(string Message, int Start, int Length);

// Reports cardinal and ordinal categories a culture does not use. ICU explicit
// values such as =0 are exact matches, not categories. i18next _zero is
// allowed on JSON suffix keys because i18next selects it when count is 0.
// Gettext numeric forms are not categories.
internal static class PluralCategoryAnalyzer
{
    private static readonly IReadOnlyList<PluralCategoryFinding> None =
        Array.Empty<PluralCategoryFinding>();

    public static string? FindForm(LocaleEntry entry)
    {
        if (entry.Plural is not { Kind: PluralFormKind.Category } plural) return null;
        if (plural.Form.Length == 0) return null;
        if (IsI18NextZeroOverride(entry, plural.Form)) return null;
        if (CldrCardinalCategories.IsAllowed(entry.Document.Culture, plural.Form)) return null;

        var (label, shown) = entry.Document.Format switch
        {
            LocaleFormat.Android => ("Android plural quantity", plural.Form),
            LocaleFormat.Json => ("i18next plural suffix", "_" + plural.Form),
            _ => ("Plural category", plural.Form),
        };
        return CldrCardinalCategories.Describe(entry.Document.Culture, shown, label);
    }

    public static IReadOnlyList<PluralCategoryFinding> FindIcu(
        string culture,
        PlaceholderMessage message)
    {
        List<PluralCategoryFinding>? findings = null;
        Walk(culture, message.Tokens, ref findings);
        return findings ?? None;
    }

    private static void Walk(
        string culture,
        IReadOnlyList<PlaceholderToken> tokens,
        ref List<PluralCategoryFinding>? findings)
    {
        foreach (var token in tokens)
        {
            if (token.Branches is null) continue;

            foreach (var branch in token.Branches)
            {
                if (branch.Selector.Length > 0 &&
                    !IsExplicitValue(branch.Selector) &&
                    !IsAllowed(culture, token.ArgumentKind, branch.Selector, out var message))
                {
                    findings ??= new List<PluralCategoryFinding>();
                    findings.Add(new PluralCategoryFinding(
                        message,
                        branch.SelectorStart,
                        branch.Selector.Length));
                }

                Walk(culture, branch.Tokens, ref findings);
            }
        }
    }

    private static bool IsAllowed(
        string culture,
        PlaceholderArgumentKind kind,
        string selector,
        out string message)
    {
        message = "";
        if (kind == PlaceholderArgumentKind.Plural)
        {
            if (CldrCardinalCategories.IsAllowed(culture, selector)) return true;
            message = CldrCardinalCategories.Describe(culture, selector, "ICU plural category");
            return false;
        }

        if (kind == PlaceholderArgumentKind.SelectOrdinal)
        {
            if (CldrOrdinalCategories.IsAllowed(culture, selector)) return true;
            message = CldrOrdinalCategories.Describe(culture, selector, "ICU ordinal category");
            return false;
        }

        return true;
    }

    // i18next uses _zero for count === 0 even when the language has no zero
    // category. Android quantity="zero" and the ICU keyword zero do not.
    private static bool IsI18NextZeroOverride(LocaleEntry entry, string form) =>
        entry.Document.Format == LocaleFormat.Json &&
        string.Equals(form, "zero", StringComparison.Ordinal);

    private static bool IsExplicitValue(string selector)
    {
        if (selector.Length < 2 || selector[0] != '=') return false;

        var sawDigit = false;
        var sawDot = false;
        for (var i = 1; i < selector.Length; i++)
        {
            var character = selector[i];
            if (character is >= '0' and <= '9')
            {
                sawDigit = true;
                continue;
            }

            if (character == '.' && !sawDot)
            {
                sawDot = true;
                continue;
            }

            return false;
        }

        return sawDigit;
    }
}
