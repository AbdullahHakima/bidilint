using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

// One finding must keep the same rule id and the same severity name in every
// report format. SARIF calls info "note", GitHub calls it "notice", and LSP
// uses the numeric scale. JUnit records info as skipped rather than a failure.
public class SeverityConsistencyTests
{
    [Fact]
    public void EveryFormat_UsesTheSameRuleIdAndSeverity()
    {
        var result = new LintResult { WorkingDirectory = "/work", BaseCulture = "en" };
        result.Diagnostics.Add(Sample("MissingKey", DiagnosticSeverity.Error, "missing"));
        result.Diagnostics.Add(Sample("ExtraKey", DiagnosticSeverity.Warning, "extra"));
        result.Diagnostics.Add(Sample("EmptyValue", DiagnosticSeverity.Info, "empty"));

        using var json = JsonDocument.Parse(Reporter.RenderJson(result));
        AssertSeverity(json.RootElement.GetProperty("findings"), "error", "warning", "info");

        var github = new StringWriter();
        GitHubAnnotations.Write(result, github, quiet: false);
        Assert.Contains("::error", github.ToString(), StringComparison.Ordinal);
        Assert.Contains("title=MissingKey", github.ToString(), StringComparison.Ordinal);
        Assert.Contains("::warning", github.ToString(), StringComparison.Ordinal);
        Assert.Contains("title=ExtraKey", github.ToString(), StringComparison.Ordinal);
        Assert.Contains("::notice", github.ToString(), StringComparison.Ordinal);
        Assert.Contains("title=EmptyValue", github.ToString(), StringComparison.Ordinal);

        using var sarif = JsonDocument.Parse(SarifReporter.Render(result));
        var sarifResults = sarif.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray().ToList();
        Assert.Equal("error", Level(sarifResults, "MissingKey"));
        Assert.Equal("warning", Level(sarifResults, "ExtraKey"));
        Assert.Equal("note", Level(sarifResults, "EmptyValue"));

        var msbuild = new StringWriter();
        MsBuildReporter.Write(result, msbuild, quiet: false);
        var msbuildText = msbuild.ToString();
        Assert.Contains(": error MissingKey:", msbuildText, StringComparison.Ordinal);
        Assert.Contains(": warning ExtraKey:", msbuildText, StringComparison.Ordinal);
        Assert.Contains(": info EmptyValue:", msbuildText, StringComparison.Ordinal);

        var lsp = new StringWriter();
        LspReporter.Write(result, lsp, quiet: false);
        using var lspDocument = JsonDocument.Parse(lsp.ToString().Trim());
        var lspDiagnostics = lspDocument.RootElement.GetProperty("params").GetProperty("diagnostics").EnumerateArray().ToList();
        Assert.Equal(1, LspSeverity(lspDiagnostics, "MissingKey"));
        Assert.Equal(2, LspSeverity(lspDiagnostics, "ExtraKey"));
        Assert.Equal(3, LspSeverity(lspDiagnostics, "EmptyValue"));

        var junit = new StringWriter();
        JUnitReporter.Write(result, junit, quiet: false);
        var junitText = junit.ToString();
        Assert.Contains("type=\"MissingKey\"", junitText, StringComparison.Ordinal);
        Assert.Contains("type=\"ExtraKey\"", junitText, StringComparison.Ordinal);
        Assert.Contains("<skipped", junitText, StringComparison.Ordinal);
        Assert.Contains("name=\"empty\"", junitText, StringComparison.Ordinal);
    }

    private static Diagnostic Sample(string code, DiagnosticSeverity severity, string key) =>
        new(code, severity, key, "/work/ar.json", Culture: "ar", Key: key);

    private static void AssertSeverity(JsonElement findings, params string[] severities)
    {
        var actual = findings.EnumerateArray().Select(item => item.GetProperty("severity").GetString()).ToArray();
        Assert.Equal(severities, actual);
        Assert.Equal(
            new[] { "MissingKey", "ExtraKey", "EmptyValue" },
            findings.EnumerateArray().Select(item => item.GetProperty("code").GetString()).ToArray());
    }

    private static string? Level(List<JsonElement> results, string ruleId) =>
        results.Single(item => item.GetProperty("ruleId").GetString() == ruleId).GetProperty("level").GetString();

    private static int LspSeverity(List<JsonElement> diagnostics, string code) =>
        diagnostics.Single(item => item.GetProperty("code").GetString() == code).GetProperty("severity").GetInt32();
}
