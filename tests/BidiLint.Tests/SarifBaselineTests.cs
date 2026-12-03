using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class SarifBaselineTests
{
    [Fact]
    public void BaselineSuppression_IsAnExternalSarifSuppression()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("locales/en.json", """{ "a": "A", "b": "B" }""");
        workspace.Write("locales/ar.json", """{ "a": "أ" }""");
        var baseline = Path.Combine(workspace.Root, "baseline.json");

        var create = workspace.RunCli(
            "locales", "--baseline", baseline, "--update-baseline", "--format", "sarif");
        Assert.Equal(ExitCodes.Ok, create.Code);

        var apply = workspace.RunCli("locales", "--baseline", baseline, "--format", "sarif");
        Assert.Equal(ExitCodes.Ok, apply.Code);
        using var document = JsonDocument.Parse(apply.Stdout);
        var result = Assert.Single(
            document.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray());
        Assert.Equal("MissingKey", result.GetProperty("ruleId").GetString());
        var suppression = result.GetProperty("suppressions")[0];
        Assert.Equal("external", suppression.GetProperty("kind").GetString());
        Assert.Equal("accepted", suppression.GetProperty("status").GetString());
        Assert.Contains("baseline", suppression.GetProperty("justification").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DiagnosticFix_BecomesASarifReplacement()
    {
        var span = new SourceSpan(new SourcePosition(2, 4, 10), new SourcePosition(2, 12, 18));
        var result = new LintResult { WorkingDirectory = "/work" };
        result.Diagnostics.Add(new Diagnostic(
            DiagnosticCodes.UnisolatedLatin,
            DiagnosticSeverity.Warning,
            "Latin run is not isolated.",
            "/work/ar.json",
            span,
            "ar",
            "hello",
            Fixes:
            [
                new DiagnosticFix(
                    "Wrap in FSI..PDI",
                    [new TextEdit(span, "\u2066BidiLint\u2069")]),
            ]));

        using var document = JsonDocument.Parse(SarifReporter.Render(result));
        var fix = document.RootElement.GetProperty("runs")[0].GetProperty("results")[0].GetProperty("fixes")[0];
        Assert.Equal("Wrap in FSI..PDI", fix.GetProperty("description").GetProperty("text").GetString());
        var replacement = fix.GetProperty("artifactChanges")[0].GetProperty("replacements")[0];
        Assert.Equal(2, replacement.GetProperty("deletedRegion").GetProperty("startLine").GetInt32());
        Assert.Equal(4, replacement.GetProperty("deletedRegion").GetProperty("startColumn").GetInt32());
        Assert.Contains("BidiLint", replacement.GetProperty("insertedContent").GetProperty("text").GetString(), StringComparison.Ordinal);
    }
}
