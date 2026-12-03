using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class GlossaryTests
{
    [Fact]
    public void WithoutAGlossary_ADroppedBrandIsQuiet()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Built with BidiLint" }""");
        workspace.Write("ar.json", """{ "hello": "مبني" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.GlossaryMismatch);
    }

    [Fact]
    public void DroppedExactTerm_IsAWarning()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Built with BidiLint" }""");
        workspace.Write("ar.json", """{ "hello": "مبني مع bidilint" }""");
        workspace.Write("bidilint.json", """{ "glossary": ["BidiLint"] }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        using var document = JsonDocument.Parse(stdout);
        var finding = Assert.Single(
            document.RootElement.GetProperty("findings").EnumerateArray(),
            item => item.GetProperty("code").GetString() == "GlossaryMismatch");
        Assert.Equal("warning", finding.GetProperty("severity").GetString());
        Assert.Contains("BidiLint", finding.GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ExactTerm_IsQuietWhenTheSpellingMatches()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Built with BidiLint" }""");
        workspace.Write("ar.json", """{ "hello": "مبني مع BidiLint" }""");
        workspace.Write("bidilint.json", """{ "glossary": ["BidiLint"] }""");

        var (_, stdout, _) = workspace.RunCli(".", "--format", "json");

        using var document = JsonDocument.Parse(stdout);
        Assert.DoesNotContain(
            document.RootElement.GetProperty("findings").EnumerateArray(),
            item => item.GetProperty("code").GetString() == "GlossaryMismatch");
    }

    [Fact]
    public void CaseInsensitiveTerm_AllowsAnotherCase()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Built with BidiLint" }""");
        workspace.Write("ar.json", """{ "hello": "مبني مع bidilint" }""");
        workspace.Write("bidilint.json", """
            { "glossary": [ { "term": "BidiLint", "match": "case-insensitive" } ] }
            """);

        var (_, stdout, _) = workspace.RunCli(".", "--format", "json");

        using var document = JsonDocument.Parse(stdout);
        Assert.DoesNotContain(
            document.RootElement.GetProperty("findings").EnumerateArray(),
            item => item.GetProperty("code").GetString() == "GlossaryMismatch");
    }

    [Fact]
    public void TermAbsentFromTheBase_IsNotRequired()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Welcome" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا" }""");
        workspace.Write("bidilint.json", """{ "glossary": ["BidiLint"] }""");

        var (_, stdout, _) = workspace.RunCli(".", "--format", "json");

        using var document = JsonDocument.Parse(stdout);
        Assert.DoesNotContain(
            document.RootElement.GetProperty("findings").EnumerateArray(),
            item => item.GetProperty("code").GetString() == "GlossaryMismatch");
    }
}
