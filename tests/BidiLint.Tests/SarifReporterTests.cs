using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class SarifReporterTests
{
    [Fact]
    public void Sarif_ReportsASpannedFindingWithRuleMetadata()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "files": "{count, plural, one {# file} few {# files} other {# files}}"
            }
            """);

        var (code, stdout, _) = workspace.RunCli(".", "--format", "sarif");

        Assert.Equal(ExitCodes.Findings, code);
        using var document = JsonDocument.Parse(stdout);
        var root = document.RootElement;
        Assert.Equal("2.1.0", root.GetProperty("version").GetString());
        Assert.Contains("sarif-schema-2.1.0.json", root.GetProperty("$schema").GetString(), StringComparison.Ordinal);

        var run = root.GetProperty("runs")[0];
        var driver = run.GetProperty("tool").GetProperty("driver");
        Assert.Equal("BidiLint", driver.GetProperty("name").GetString());
        Assert.Equal(ToolInfo.Version, driver.GetProperty("version").GetString());

        var rules = driver.GetProperty("rules");
        var plural = Assert.Single(
            rules.EnumerateArray(),
            rule => rule.GetProperty("id").GetString() == "PluralMismatch");
        Assert.Equal("error", plural.GetProperty("defaultConfiguration").GetProperty("level").GetString());
        Assert.Contains("#pluralmismatch", plural.GetProperty("helpUri").GetString(), StringComparison.Ordinal);

        var result = Assert.Single(run.GetProperty("results").EnumerateArray());
        Assert.Equal("PluralMismatch", result.GetProperty("ruleId").GetString());
        Assert.Equal(plural.GetProperty("id").GetString(), result.GetProperty("ruleId").GetString());
        Assert.Equal(
            IndexOf(rules, "PluralMismatch"),
            result.GetProperty("ruleIndex").GetInt32());
        Assert.Equal("error", result.GetProperty("level").GetString());
        Assert.Contains("[files]", result.GetProperty("message").GetProperty("text").GetString(), StringComparison.Ordinal);

        var region = result.GetProperty("locations")[0]
            .GetProperty("physicalLocation");
        Assert.Equal("en.json", region.GetProperty("artifactLocation").GetProperty("uri").GetString());
        Assert.True(region.GetProperty("region").GetProperty("startLine").GetInt32() >= 1);
        Assert.True(region.GetProperty("region").GetProperty("startColumn").GetInt32() >= 1);
        Assert.Equal("en", result.GetProperty("properties").GetProperty("culture").GetString());
        Assert.Equal("files", result.GetProperty("properties").GetProperty("key").GetString());
    }

    [Fact]
    public void Sarif_MissingKeyLinksTheBaseLocation()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", """{ }""");

        var (_, stdout, _) = workspace.RunCli(".", "--format", "sarif");

        using var document = JsonDocument.Parse(stdout);
        var result = Assert.Single(
            document.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray(),
            item => item.GetProperty("ruleId").GetString() == "MissingKey");
        Assert.Equal("error", result.GetProperty("level").GetString());
        Assert.Equal(
            "ar.json",
            result.GetProperty("locations")[0]
                .GetProperty("physicalLocation")
                .GetProperty("artifactLocation")
                .GetProperty("uri")
                .GetString());
        var related = result.GetProperty("relatedLocations")[0].GetProperty("physicalLocation");
        Assert.Equal("en.json", related.GetProperty("artifactLocation").GetProperty("uri").GetString());
        Assert.True(related.GetProperty("region").GetProperty("startLine").GetInt32() >= 1);
    }

    [Fact]
    public void Sarif_WarningLevelAndEscapedUri()
    {
        var result = new LintResult { WorkingDirectory = "/work" };
        result.Diagnostics.Add(new Diagnostic(
            DiagnosticCodes.ExtraKey,
            DiagnosticSeverity.Warning,
            "dead text",
            "/work/dir/a b.json",
            Culture: "ar",
            Key: "extra"));

        using var document = JsonDocument.Parse(SarifReporter.Render(result));
        var finding = document.RootElement.GetProperty("runs")[0].GetProperty("results")[0];
        Assert.Equal("warning", finding.GetProperty("level").GetString());
        Assert.Equal(
            "dir/a%20b.json",
            finding.GetProperty("locations")[0]
                .GetProperty("physicalLocation")
                .GetProperty("artifactLocation")
                .GetProperty("uri")
                .GetString());
    }

    [Fact]
    public void ConfigFormat_SelectsSarif()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "a": "A" }""");
        workspace.Write("ar.json", """{ "a": "أ", "extra": "زائد" }""");
        workspace.Write("bidilint.json", """{ "output": { "format": "sarif" } }""");

        var (code, stdout, _) = workspace.RunCli(".");

        Assert.Equal(ExitCodes.Ok, code);
        using var document = JsonDocument.Parse(stdout);
        var finding = Assert.Single(
            document.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray());
        Assert.Equal("ExtraKey", finding.GetProperty("ruleId").GetString());
        Assert.Equal("warning", finding.GetProperty("level").GetString());
    }

    private static int IndexOf(JsonElement rules, string id)
    {
        var index = 0;
        foreach (var rule in rules.EnumerateArray())
        {
            if (rule.GetProperty("id").GetString() == id) return index;
            index++;
        }

        throw new InvalidOperationException($"Rule {id} was not in the SARIF driver.");
    }
}
