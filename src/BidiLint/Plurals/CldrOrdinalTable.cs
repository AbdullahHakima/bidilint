namespace BidiLint;

// Ordinal plural categories from CLDR 47
// common/supplemental/ordinals.xml. The mask omits "other", which every
// locale has. "root" is excluded. Regenerate from that file when the
// CLDR pin moves; do not edit the locale lists by hand.
internal static class CldrOrdinalTable
{
    internal const byte Zero = 1;
    internal const byte One = 2;
    internal const byte Two = 4;
    internal const byte Few = 8;
    internal const byte Many = 16;

    internal const byte Other = 0;
    internal const byte OneTwoFew = One | Two | Few;
    internal const byte OneTwoFewMany = One | Two | Few | Many;
    internal const byte OneMany = One | Many;
    internal const byte ZeroOneFew = Zero | One | Few;
    internal const byte OneTwoMany = One | Two | Many;
    internal const byte OneFewMany = One | Few | Many;
    internal const byte All = Zero | One | Two | Few | Many;

    internal static readonly IReadOnlyDictionary<string, byte> Masks = Create();

    private static Dictionary<string, byte> Create()
    {
        var masks = new Dictionary<string, byte>(105, StringComparer.Ordinal);
        Add(masks, Other, "af", "am", "an", "ar", "ast", "bg", "bs", "ce", "cs", "da", "de",
            "dsb", "el", "es", "et", "eu", "fa", "fi", "fy", "gl", "gsw", "he", "hr", "hsb",
            "ia", "id", "in", "is", "iw", "ja", "km", "kn", "ko", "ky", "lt", "lv", "ml",
            "mn", "my", "nb", "nl", "no", "pa", "pl", "prg", "ps", "pt", "ru", "sd", "sh",
            "si", "sk", "sl", "sr", "sw", "ta", "te", "th", "tpi", "tr", "ur", "uz", "yue",
            "zh", "zu");
        Add(masks, One, "sv", "bal", "fil", "fr", "ga", "hy", "lo", "mo", "ms", "ro", "tl",
            "vi", "hu", "ne");
        Add(masks, Few, "be", "uk", "tk");
        Add(masks, ZeroOneFew, "blo");
        Add(masks, OneTwoFew, "en", "mr", "gd", "ca");
        Add(masks, Many, "kk", "it", "lld", "sc", "scn", "vec", "lij");
        Add(masks, OneMany, "ka", "sq", "kw");
        Add(masks, OneTwoMany, "mk");
        Add(masks, OneFewMany, "az");
        Add(masks, OneTwoFewMany, "gu", "hi", "as", "bn", "or");
        Add(masks, All, "cy");
        return masks;
    }

    private static void Add(Dictionary<string, byte> masks, byte mask, params string[] locales)
    {
        foreach (var locale in locales)
            masks.Add(locale, mask);
    }
}
