using Xunit;

namespace BidiLint.Tests;

public class ArabicPunctuationTests
{
    [Fact]
    public void AsciiMarksNextToArabicLetters_AreFlagged()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "q": "Hello?", "list": "one; two", "comma": "Hello, world" }""");
        workspace.Write("ar.json", """{ "q": "مرحبا?", "list": "أولا; ثانيا", "comma": "مرحبا, عالم" }""");

        var result = workspace.Lint();
        var findings = result.Diagnostics
            .Where(diagnostic => diagnostic.Code == DiagnosticCodes.ArabicPunctuation)
            .Select(diagnostic => diagnostic.Key)
            .OrderBy(key => key, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "comma", "list", "q" }, findings);
        Assert.Contains(
            result.Diagnostics,
            diagnostic => diagnostic.Key == "q" && diagnostic.Message.Contains("U+061F", StringComparison.Ordinal));
    }

    [Fact]
    public void ArabicMarks_DigitCommas_AndUrls_AreQuiet()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "ok": "Hello", "price": "1,000", "url": "https://example.com/a,b" }""");
        workspace.Write("ar.json", """
            {
              "ok": "مرحبا؟ أولاً؛ ثانياً",
              "price": "السعر 1,000 ريال",
              "url": "انظر https://example.com/a,b الآن"
            }
            """);

        var result = workspace.Lint();

        Assert.DoesNotContain(
            result.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.ArabicPunctuation);
    }

    [Fact]
    public void EnglishFile_CanQuoteArabicWithoutAFinding()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "note": "The word مرحبا, means hello?" }""");
        workspace.Write("ar.json", """{ "note": "ملاحظة" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(
            result.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.ArabicPunctuation && diagnostic.Culture == "en");
    }

    [Fact]
    public void ArabicPunctuation_CanBeTurnedOff()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("bidilint.json", """{ "rules": { "ArabicPunctuation": "off" } }""");
        workspace.Write("en.json", """{ "q": "Hello?" }""");
        workspace.Write("ar.json", """{ "q": "مرحبا?" }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.DoesNotContain("ArabicPunctuation", stdout, StringComparison.Ordinal);
    }
}
