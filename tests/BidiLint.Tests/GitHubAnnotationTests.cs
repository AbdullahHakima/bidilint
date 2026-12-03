using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class GitHubAnnotationTests
{
    [Fact]
    public void EscapesWorkflowCommandText()
    {
        Assert.Equal("100%25%0Aok", GitHubAnnotations.EscapeData("100%\nok"));
        Assert.Equal("a%3A%2Cb%250", GitHubAnnotations.EscapeProperty("a:,b%0"));
    }

    [Fact]
    public void Annotation_IncludesFileLineColumnAndTitle()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "files": "{count, plural, one {# file} few {# files} other {# files}}"
            }
            """);

        var (code, stdout, _) = workspace.RunCli(".", "--format", "github");

        Assert.Equal(ExitCodes.Findings, code);
        var annotation = Assert.Single(
            stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries),
            line => line.StartsWith("::", StringComparison.Ordinal));
        Assert.StartsWith("::error ", annotation, StringComparison.Ordinal);
        Assert.Contains("file=en.json", annotation, StringComparison.Ordinal);
        Assert.Contains("line=", annotation, StringComparison.Ordinal);
        Assert.Contains("col=", annotation, StringComparison.Ordinal);
        Assert.Contains("title=PluralMismatch", annotation, StringComparison.Ordinal);
        Assert.Contains("ICU plural category", annotation, StringComparison.Ordinal);
        Assert.Contains("[files]", annotation, StringComparison.Ordinal);
    }

    [Fact]
    public void Quiet_OmitsWarningAnnotations()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "a": "A", "b": "B" }""");
        workspace.Write("ar.json", """{ "a": "أ", "extra": "زائد" }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "github", "--quiet");

        Assert.Equal(ExitCodes.Findings, code);
        Assert.Contains("::error ", stdout, StringComparison.Ordinal);
        Assert.Contains("title=MissingKey", stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("::warning ", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfigFormat_EmitsWarningAnnotations()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "a": "A" }""");
        workspace.Write("ar.json", """{ "a": "أ", "extra": "زائد" }""");
        workspace.Write("bidilint.json", """{ "output": { "format": "github" } }""");

        var (code, stdout, _) = workspace.RunCli(".");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("::warning ", stdout, StringComparison.Ordinal);
        Assert.Contains("title=ExtraKey", stdout, StringComparison.Ordinal);
        Assert.Contains("file=ar.json", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void PropertyComma_IsEscaped()
    {
        var result = new LintResult { WorkingDirectory = "/work" };
        var diagnostic = new Diagnostic(
            "ExtraKey",
            DiagnosticSeverity.Warning,
            "dead",
            "/work/a,b.json",
            Key: "name");
        result.Diagnostics.Add(diagnostic);

        var line = GitHubAnnotations.Format(result, diagnostic);

        Assert.StartsWith("::warning ", line, StringComparison.Ordinal);
        Assert.Contains("file=a%2Cb.json", line, StringComparison.Ordinal);
        Assert.Contains("title=ExtraKey", line, StringComparison.Ordinal);
        Assert.EndsWith("::dead [name]", line, StringComparison.Ordinal);
    }
}
