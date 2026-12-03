using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class DialectOverrideTests
{
    [Fact]
    public void PathOverride_SelectsPrintfWhereTheGlobalDialectDoesNot()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("legacy/en.json", """{ "hello": "Hello %s" }""");
        workspace.Write("legacy/ar.json", """{ "hello": "مرحبا" }""");
        workspace.Write("bidilint.json", """
            {
              "placeholderDialects": ["icu"],
              "placeholderDialectOverrides": [
                { "path": "legacy/**", "dialect": "printf" }
              ]
            }
            """);

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Findings, code);
        using var document = JsonDocument.Parse(stdout);
        var finding = Assert.Single(
            document.RootElement.GetProperty("findings").EnumerateArray(),
            item => item.GetProperty("code").GetString() == "PlaceholderMismatch");
        Assert.Equal("ar", finding.GetProperty("culture").GetString());
        Assert.Equal("hello", finding.GetProperty("key").GetString());
    }

    [Fact]
    public void GlobalIcuDialect_DoesNotTreatPrintfAsAPlaceholder()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("legacy/en.json", """{ "hello": "Hello %s" }""");
        workspace.Write("legacy/ar.json", """{ "hello": "مرحبا" }""");
        workspace.Write("bidilint.json", """{ "placeholderDialects": ["icu"] }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        using var document = JsonDocument.Parse(stdout);
        Assert.Equal(0, document.RootElement.GetProperty("findings").GetArrayLength());
    }

    [Fact]
    public void NoneOverride_SkipsOneTreeAndLeavesAnotherChecked()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("skip/en.json", """{ "hello": "Hello {0}" }""");
        workspace.Write("skip/ar.json", """{ "hello": "مرحبا" }""");
        workspace.Write("keep/en.json", """{ "hello": "Hello {0}" }""");
        workspace.Write("keep/ar.json", """{ "hello": "مرحبا" }""");
        workspace.Write("bidilint.json", """
            {
              "placeholderDialectOverrides": [
                { "path": "skip/**", "dialect": "none" }
              ]
            }
            """);

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Findings, code);
        using var document = JsonDocument.Parse(stdout);
        var findings = document.RootElement.GetProperty("findings").EnumerateArray()
            .Where(item => item.GetProperty("code").GetString() == "PlaceholderMismatch")
            .Select(item => item.GetProperty("file").GetString())
            .ToArray();
        Assert.Single(findings);
        Assert.Contains("keep/ar.json", findings[0], StringComparison.Ordinal);
    }

    [Fact]
    public void FirstMatchingOverrideWins()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("legacy/en.json", """{ "hello": "Hello %s" }""");
        workspace.Write("legacy/ar.json", """{ "hello": "مرحبا" }""");
        workspace.Write("bidilint.json", """
            {
              "placeholderDialects": ["icu"],
              "placeholderDialectOverrides": [
                { "path": "**", "dialect": "icu" },
                { "path": "legacy/**", "dialect": "printf" }
              ]
            }
            """);

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        using var document = JsonDocument.Parse(stdout);
        Assert.Equal(0, document.RootElement.GetProperty("findings").GetArrayLength());
    }

    [Fact]
    public void UnknownOverrideDialect_IsAConfigError()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("bidilint.json", """
            {
              "placeholderDialectOverrides": [
                { "path": "**", "dialect": "fluent" }
              ]
            }
            """);

        var (code, _, stderr) = workspace.RunCli(".");

        Assert.Equal(ExitCodes.Usage, code);
        Assert.Contains("dialect is unknown", stderr, StringComparison.Ordinal);
    }
}
