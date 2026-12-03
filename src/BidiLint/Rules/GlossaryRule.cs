namespace BidiLint;

// Opt-in brand and product terms. A term is required only in values whose
// base string already contains it. An empty glossary checks nothing.
// Isolation of Latin terms stays on UnisolatedLatin.
internal static class GlossaryRule
{
    public static IReadOnlyList<string> MissingTerms(
        string baseValue,
        string targetValue,
        IReadOnlyList<GlossaryTerm> glossary)
    {
        if (glossary.Count == 0) return Array.Empty<string>();

        var missing = new List<string>();
        foreach (var term in glossary)
        {
            var comparison = term.CaseSensitive
                ? StringComparison.Ordinal
                : StringComparison.OrdinalIgnoreCase;
            if (baseValue.Contains(term.Term, comparison) &&
                !targetValue.Contains(term.Term, comparison))
            {
                missing.Add(term.Term);
            }
        }

        return missing;
    }
}
