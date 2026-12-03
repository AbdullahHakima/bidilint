using Xunit;

namespace BidiLint.Tests;

public class MarkupAnalyzerTests
{
    [Fact]
    public void DroppedTag_IsAMarkupMismatch()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello <b>{0}</b>" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا {0}" }""");

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.MarkupMismatch);

        Assert.Equal("ar", finding.Culture);
        Assert.Equal("hello", finding.Key);
        Assert.Contains("expected [b, /b]", finding.Message, StringComparison.Ordinal);
        Assert.Contains("found []", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SameTagsWithTranslatedText_AreNotAMismatch()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello <b>{0}</b>" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا <b>{0}</b>" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code is DiagnosticCodes.MarkupMismatch or DiagnosticCodes.HtmlUnbalanced);
    }

    [Fact]
    public void ReorderedTags_AreAMismatch()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "<b><i>Hello</i></b>" }""");
        workspace.Write("ar.json", """{ "hello": "<i><b>مرحبا</b></i>" }""");

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.MarkupMismatch);

        Assert.Contains("expected [b, i, /i, /b]", finding.Message, StringComparison.Ordinal);
        Assert.Contains("found [i, b, /b, /i]", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void VoidTags_MatchWithOrWithoutASlash()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello<br>there" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا<br/>هناك" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code is DiagnosticCodes.MarkupMismatch or DiagnosticCodes.HtmlUnbalanced);
    }

    [Fact]
    public void UnclosedTag_IsHtmlUnbalanced()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello <b>there" }""");

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.HtmlUnbalanced);

        Assert.Contains("Tag \"b\" is not closed.", finding.Message, StringComparison.Ordinal);
        Assert.Equal("<b>", Slice(result, finding));
    }

    [Fact]
    public void StrayClose_IsHtmlUnbalanced()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello </b>" }""");

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.HtmlUnbalanced);

        Assert.Contains("no matching open tag", finding.Message, StringComparison.Ordinal);
        Assert.Equal("</b>", Slice(result, finding));
    }

    [Fact]
    public void MismatchedClose_IsHtmlUnbalanced()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "<b><i>Hello</b></i>" }""");

        var result = workspace.Lint();

        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.HtmlUnbalanced &&
            diagnostic.Message.Contains("does not match open tag \"i\"", StringComparison.Ordinal));
    }

    [Fact]
    public void LessThanInProse_IsNotMarkup()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "a < b and 1 < 2" }""");
        workspace.Write("ar.json", """{ "hello": "أ < ب" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code is DiagnosticCodes.MarkupMismatch or DiagnosticCodes.HtmlUnbalanced);
    }

    [Fact]
    public void MarkupMismatch_CanBeTurnedOff()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello <b>there</b>" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا" }""");
        workspace.Write("bidilint.json", """{ "rules": { "MarkupMismatch": "off" } }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.DoesNotContain("MarkupMismatch", stdout, StringComparison.Ordinal);
    }

    private static string Slice(LintResult result, Diagnostic finding)
    {
        Assert.NotNull(finding.Span);
        Assert.NotNull(finding.FilePath);
        var document = Assert.Single(result.Documents, item => item.FilePath == finding.FilePath);
        var span = finding.Span!.Value;
        return document.Source.Text.Substring(
            span.Start.Offset,
            span.End.Offset - span.Start.Offset);
    }
}
