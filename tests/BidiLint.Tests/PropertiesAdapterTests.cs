using Xunit;

namespace BidiLint.Tests;

public class PropertiesAdapterTests
{
    [Fact]
    public void Bundles_ShareAResourceSetAndDecodeEscapes()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("i18n/messages.properties", """
            # comment
            greeting = Hello {0}
            continued = Hello \
              world
            """);
        workspace.Write("i18n/messages_ar.properties", """
            greeting = \u0645\u0631\u062d\u0628\u0627
            continued = \u0645\u0631\u062d\u0628\u0627
            """);

        var result = workspace.Lint();
        var greeting = Assert.Single(
            result.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.PlaceholderMismatch && diagnostic.Key == "greeting");
        Assert.Equal("ar", greeting.Culture);
        Assert.Contains(
            result.Documents.SelectMany(document => document.Entries.Values),
            entry => entry.Key == "continued" && entry.Value == "Hello world" && entry.Document.Culture == "en");
        Assert.All(
            result.Documents.Where(document => document.Format == LocaleFormat.Properties),
            document => Assert.Equal("i18n/messages", document.ResourceSet));
    }

    [Fact]
    public void RegionSuffix_AndDuplicateKey()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("messages_en.properties", "greeting=Hello\n");
        workspace.Write("messages_ar_EG.properties", """
            greeting=Hello
            greeting=Again
            """);

        var load = workspace.Load();
        var arabic = Assert.Single(load.Documents, document => document.Culture == "ar-EG");
        Assert.Equal("Hello", arabic.Entries["greeting"].Value);
        Assert.Contains(load.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.DuplicateKey);
    }

    [Fact]
    public void BadUnicodeEscape_IsMalformed()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("messages.properties", "greeting=\\u12\n");

        var load = workspace.Load();

        Assert.Contains(load.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.MalformedFile);
        Assert.Empty(load.Documents[0].Entries);
    }
}
