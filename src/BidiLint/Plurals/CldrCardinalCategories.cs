namespace BidiLint;

// CLDR 47 cardinal categories for a BCP-47 culture. A language missing from
// the table is not guessed: a real category keyword is left alone, and any
// other keyword is rejected.
internal static class CldrCardinalCategories
{
    public const string Version = "47";

    public static bool UsesOnlyOther(string culture) =>
        TryGetMask(culture, out var mask) && mask == CldrCardinalTable.Other;

    public static bool IsAllowed(string culture, string category)
    {
        if (string.Equals(category, "other", StringComparison.Ordinal)) return true;
        if (!TryGetMask(culture, out var mask)) return IsKnownKeyword(category);

        return category switch
        {
            "zero" => Has(mask, CldrCardinalTable.Zero),
            "one" => Has(mask, CldrCardinalTable.One),
            "two" => Has(mask, CldrCardinalTable.Two),
            "few" => Has(mask, CldrCardinalTable.Few),
            "many" => Has(mask, CldrCardinalTable.Many),
            _ => false,
        };
    }

    public static string Describe(string culture, string shown, string label)
    {
        if (!TryGetMask(culture, out var mask))
        {
            return $"{label} \"{shown}\" is not a CLDR {Version} cardinal category.";
        }

        var name = CultureTag.TryParse(culture, out var tag) && tag is not null
            ? tag.Name
            : culture;
        return
            $"{label} \"{shown}\" is not a CLDR {Version} cardinal category for {name}. Expected {FormatExpected(mask)}.";
    }

    private static bool TryGetMask(string culture, out byte mask)
    {
        mask = 0;
        if (!CultureTag.TryParse(culture, out var tag) || tag is null) return false;

        // A region-specific rule wins over the language, as with pt_PT in CLDR.
        if (tag.Region is not null &&
            CldrCardinalTable.Masks.TryGetValue($"{tag.Language}_{tag.Region}", out mask))
        {
            return true;
        }

        return CldrCardinalTable.Masks.TryGetValue(tag.Language, out mask);
    }

    private static bool IsKnownKeyword(string category) =>
        category is "zero" or "one" or "two" or "few" or "many" or "other";

    private static bool Has(byte mask, byte flag) => (mask & flag) != 0;

    private static string FormatExpected(byte mask)
    {
        var names = new List<string>(6);
        if (Has(mask, CldrCardinalTable.Zero)) names.Add("zero");
        if (Has(mask, CldrCardinalTable.One)) names.Add("one");
        if (Has(mask, CldrCardinalTable.Two)) names.Add("two");
        if (Has(mask, CldrCardinalTable.Few)) names.Add("few");
        if (Has(mask, CldrCardinalTable.Many)) names.Add("many");
        names.Add("other");

        if (names.Count == 1) return names[0];
        if (names.Count == 2) return $"{names[0]} or {names[1]}";
        return string.Join(", ", names.Take(names.Count - 1)) + ", or " + names[^1];
    }
}
