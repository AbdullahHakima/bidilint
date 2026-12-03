using Xunit;

namespace BidiLint.Tests;

public class WhitespaceDriftTests
{
    [Fact]
    public void LeadingSpace_IsReported()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", """{ "hello": " مرحبا" }""");

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.WhitespaceDrift);

        Assert.Equal(DiagnosticSeverity.Warning, finding.Severity);
        Assert.Contains("leading whitespace differs", finding.Message, StringComparison.Ordinal);
        Assert.Equal("ar", finding.Culture);
    }

    [Fact]
    public void TrailingSpaceAndNewline_AreReportedTogether()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", "{\n  \"hello\": \"مرحبا\\n\"\n}\n");

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.WhitespaceDrift);

        Assert.Contains("trailing whitespace differs", finding.Message, StringComparison.Ordinal);
        Assert.Contains("newline count differs (expected 0, found 1)", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RepeatedSpaces_AreReported()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello there" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا  هناك" }""");

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.WhitespaceDrift);

        Assert.Contains("repeated spaces differ", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SameShape_IsQuiet()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello there" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا هناك" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.WhitespaceDrift);
    }

    [Fact]
    public void EmptyValue_StaysOnEmptyValue()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", """{ "hello": "   " }""");

        var result = workspace.Lint();

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.EmptyValue);
        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.WhitespaceDrift);
    }

    [Fact]
    public void WhitespaceDrift_CanBeTurnedOff()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", """{ "hello": " مرحبا" }""");
        workspace.Write("bidilint.json", """{ "rules": { "WhitespaceDrift": "off" } }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.DoesNotContain("WhitespaceDrift", stdout, StringComparison.Ordinal);
    }
}
