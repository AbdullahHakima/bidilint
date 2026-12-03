using Xunit;

namespace BidiLint.Tests;

public class YamlAdapterTests
{
    [Fact]
    public void NestedYaml_ComparesCulturesAndReportsADroppedPlaceholder()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.yml", """
            greeting: "Hello {0}"
            nav:
              home: Home
            """);
        workspace.Write("ar.yml", """
            greeting: مرحبا
            nav:
              home: الرئيسية
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PlaceholderMismatch);

        Assert.Equal("greeting", finding.Key);
        Assert.Equal("ar", finding.Culture);
        var load = workspace.Load();
        Assert.Equal("الرئيسية", Assert.Single(load.Documents, document => document.Culture == "ar").Entries["nav.home"].Value);
    }

    [Fact]
    public void CultureDirectoryYaml_IsDiscovered()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("locales/en/app.yaml", """
            title: Sewing
            """);
        workspace.Write("locales/ar/app.yaml", """
            title: خياطة
            """);

        var load = workspace.Load();

        Assert.Empty(load.Diagnostics);
        Assert.Equal(2, load.Documents.Count);
        Assert.All(load.Documents, document => Assert.Equal("locales/app.yaml", document.ResourceSet));
    }

    [Fact]
    public void MultilineScalar_IsMalformed()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.yml", """
            greeting: |
              Hello
            """);

        var load = workspace.Load();

        Assert.Contains(load.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.MalformedFile &&
            diagnostic.Message.Contains("Multiline", StringComparison.Ordinal));
        Assert.Empty(load.Documents[0].Entries);
    }

    [Fact]
    public void DuplicateKey_KeepsTheFirstValue()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.yml", """
            greeting: Hello
            greeting: Again
            """);

        var load = workspace.Load();

        Assert.Contains(load.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.DuplicateKey);
        Assert.Equal("Hello", load.Documents[0].Entries["greeting"].Value);
    }
}
