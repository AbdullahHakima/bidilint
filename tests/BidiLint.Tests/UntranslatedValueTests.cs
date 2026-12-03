using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class UntranslatedValueTests
{
    [Fact]
    public void CopiedSentence_IsAWarning()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Welcome back" }""");
        workspace.Write("ar.json", """{ "hello": "Welcome back" }""");

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.UntranslatedValue);

        Assert.Equal(DiagnosticSeverity.Warning, finding.Severity);
        Assert.Equal("ar", finding.Culture);
        Assert.Equal("hello", finding.Key);
        Assert.Contains("identical to en", finding.Message, StringComparison.Ordinal);
        Assert.NotNull(finding.Related);
    }

    [Fact]
    public void TranslatedSentence_IsNotUntranslated()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Welcome back" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا بعودتك" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.UntranslatedValue);
    }

    [Fact]
    public void PlaceholderOnlyValue_IsNotUntranslated()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "{0}" }""");
        workspace.Write("ar.json", """{ "hello": "{0}" }""");

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.UntranslatedValue);
    }

    [Fact]
    public void AllowedValue_IsNotUntranslated()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "OK" }""");
        workspace.Write("ar.json", """{ "hello": "OK" }""");
        workspace.Write("bidilint.json", """
            { "rules": { "UntranslatedValue": { "allow": ["OK"] } } }
            """);

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        using var document = JsonDocument.Parse(stdout);
        Assert.Equal(0, document.RootElement.GetProperty("findings").GetArrayLength());
    }

    [Fact]
    public void UntranslatedValue_CanBeTurnedOff()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Welcome back" }""");
        workspace.Write("ar.json", """{ "hello": "Welcome back" }""");
        workspace.Write("bidilint.json", """{ "rules": { "UntranslatedValue": "off" } }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.DoesNotContain("UntranslatedValue", stdout, StringComparison.Ordinal);
    }
}
