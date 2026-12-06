using Xunit;

namespace BidiLint.Tests;

public class StrayDiacriticTests
{
    [Fact]
    public void HarakatOnLetters_AreQuiet()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "word": "Hello" }""");
        workspace.Write("ar.json", """{ "word": "مَرْحَبًا" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(
            result.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.StrayDiacritic);
    }

    [Fact]
    public void LeadingOrSpacedHarakat_AreFlagged()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "lead": "Hello", "gap": "Hello" }""");
        workspace.Write("ar.json", "{\"lead\":\"\\u064E\u0645\u0631\u062D\u0628\u0627\",\"gap\":\"\u0645\u0631\u062D\u0628\u0627 \\u064E\"}");

        var result = workspace.Lint();
        var keys = result.Diagnostics
            .Where(diagnostic => diagnostic.Code == DiagnosticCodes.StrayDiacritic)
            .Select(diagnostic => diagnostic.Key)
            .OrderBy(key => key, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "gap", "lead" }, keys);
        Assert.Contains(
            result.Diagnostics,
            diagnostic => diagnostic.Key == "lead" && diagnostic.Message.Contains("U+064E", StringComparison.Ordinal));
    }

    [Fact]
    public void EnglishNote_CanShowAHaraka()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "note": "A fatha looks like \u064E." }""");
        workspace.Write("ar.json", """{ "note": "ملاحظة" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(
            result.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.StrayDiacritic);
    }

    [Fact]
    public void StrayDiacritic_CanBeTurnedOff()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("bidilint.json", """{ "rules": { "StrayDiacritic": "off" } }""");
        workspace.Write("en.json", """{ "lead": "Hello" }""");
        workspace.Write("ar.json", """{ "lead": "\u064Eمرحبا" }""");

        var (_, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.DoesNotContain("StrayDiacritic", stdout, StringComparison.Ordinal);
    }
}
