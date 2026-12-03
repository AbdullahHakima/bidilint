namespace BidiLint;

// Cardinal plural categories from CLDR 47
// common/supplemental/plurals.xml. The mask omits "other", which every
// locale has. "root" is excluded. Regenerate from that file when the
// CLDR pin moves; do not edit the locale lists by hand.
internal static class CldrCardinalTable
{
    internal const byte Zero = 1;
    internal const byte One = 2;
    internal const byte Two = 4;
    internal const byte Few = 8;
    internal const byte Many = 16;

    internal const byte Other = 0;
    internal const byte ZeroOne = Zero | One;
    internal const byte OneTwo = One | Two;
    internal const byte OneFew = One | Few;
    internal const byte OneTwoFew = One | Two | Few;
    internal const byte OneMany = One | Many;
    internal const byte OneFewMany = One | Few | Many;
    internal const byte OneTwoFewMany = One | Two | Few | Many;
    internal const byte All = Zero | One | Two | Few | Many;

    internal static readonly IReadOnlyDictionary<string, byte> Masks = Create();

    private static Dictionary<string, byte> Create()
    {
        var masks = new Dictionary<string, byte>(221, StringComparer.Ordinal);
        Add(masks, Other, "bm", "bo", "dz", "hnj", "id", "ig", "ii", "in", "ja", "jbo", "jv",
            "jw", "kde", "kea", "km", "ko", "lkt", "lo", "ms", "my", "nqo", "osa", "sah",
            "ses", "sg", "su", "th", "to", "tpi", "vi", "wo", "yo", "yue", "zh");
        Add(masks, One, "am", "as", "bn", "doi", "fa", "gu", "hi", "kn", "pcm", "zu", "ff",
            "hy", "kab", "ast", "de", "en", "et", "fi", "fy", "gl", "ia", "io", "ji", "lij",
            "nl", "sc", "sv", "sw", "ur", "yi", "si", "ak", "bho", "csw", "guw", "ln", "mg",
            "nso", "pa", "ti", "wa", "tzm", "af", "an", "asa", "az", "bal", "bem", "bez",
            "bg", "brx", "ce", "cgg", "chr", "ckb", "dv", "ee", "el", "eo", "eu", "fo",
            "fur", "gsw", "ha", "haw", "hu", "jgo", "jmc", "ka", "kaj", "kcg", "kk", "kkj",
            "kl", "ks", "ksb", "ku", "ky", "lb", "lg", "mas", "mgo", "ml", "mn", "mr", "nah",
            "nb", "nd", "ne", "nn", "nnh", "no", "nr", "ny", "nyn", "om", "or", "os", "pap",
            "ps", "rm", "rof", "rwk", "saq", "sd", "sdh", "seh", "sn", "so", "sq", "ss",
            "ssy", "st", "syr", "ta", "te", "teo", "tig", "tk", "tn", "tr", "ts", "ug", "uz",
            "ve", "vo", "vun", "wae", "xh", "xog", "da", "is", "mk", "ceb", "fil", "tl");
        Add(masks, ZeroOne, "lv", "prg", "lag", "blo", "ksh");
        Add(masks, OneTwo, "he", "iw", "iu", "naq", "sat", "se", "sma", "smi", "smj", "smn",
            "sms");
        Add(masks, OneFew, "shi", "mo", "ro", "bs", "hr", "sh", "sr");
        Add(masks, OneTwoFew, "gd", "sl", "dsb", "hsb");
        Add(masks, OneMany, "fr", "pt", "ca", "it", "lld", "pt_PT", "scn", "vec", "es");
        Add(masks, OneFewMany, "cs", "sk", "pl", "be", "lt", "ru", "uk");
        Add(masks, OneTwoFewMany, "br", "mt", "ga", "gv");
        Add(masks, All, "kw", "ar", "ars", "cy");
        return masks;
    }

    private static void Add(Dictionary<string, byte> masks, byte mask, params string[] locales)
    {
        foreach (var locale in locales)
            masks.Add(locale, mask);
    }
}
