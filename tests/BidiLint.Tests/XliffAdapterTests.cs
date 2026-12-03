using Xunit;

namespace BidiLint.Tests;

public class XliffAdapterTests
{
    [Fact]
    public void Xliff12_PairsSourceAndTargetAndReportsADroppedPlaceholder()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("messages.xlf", """
            <?xml version="1.0" encoding="utf-8"?>
            <xliff version="1.2">
              <file original="app" source-language="en" target-language="ar">
                <body>
                  <trans-unit id="greeting">
                    <source>Hello {0}</source>
                    <target>مرحبا</target>
                  </trans-unit>
                  <group id="nav">
                    <trans-unit id="home">
                      <source>Home</source>
                      <target>الرئيسية</target>
                    </trans-unit>
                  </group>
                </body>
              </file>
            </xliff>
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PlaceholderMismatch);

        Assert.Equal("ar", finding.Culture);
        Assert.Equal("greeting", finding.Key);
        var load = workspace.Load();
        var ar = Assert.Single(load.Documents, document => document.Culture == "ar");
        Assert.Equal("الرئيسية", ar.Entries["nav.home"].Value);
        Assert.Equal("messages", ar.ResourceSet);
    }

    [Fact]
    public void Xliff12_InlinePlaceholder_IsVisibleToComparison()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("messages.xlf", """
            <?xml version="1.0" encoding="utf-8"?>
            <xliff version="1.2">
              <file original="app" source-language="en" target-language="ar">
                <body>
                  <trans-unit id="count">
                    <source>Items <x id="count"/></source>
                    <target>عناصر</target>
                  </trans-unit>
                </body>
              </file>
            </xliff>
            """);

        var result = workspace.Lint();

        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PlaceholderMismatch &&
            diagnostic.Key == "count");
    }

    [Fact]
    public void Xliff20_UsesSrcLangAndTrgLang()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("app.ar.xliff", """
            <?xml version="1.0" encoding="utf-8"?>
            <xliff version="2.0" srcLang="en" trgLang="ar">
              <file id="app">
                <unit id="hello">
                  <segment>
                    <source>Hello</source>
                    <target>مرحبا BidiLint</target>
                  </segment>
                </unit>
              </file>
            </xliff>
            """);

        var result = workspace.Lint();

        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.UnisolatedLatin &&
            diagnostic.Culture == "ar" &&
            diagnostic.Key == "hello");
        var load = workspace.Load();
        Assert.Equal("app", Assert.Single(load.Documents, document => document.Culture == "en").ResourceSet);
    }

    [Fact]
    public void MissingTargetElement_IsAMissingKey()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("messages.xlf", """
            <?xml version="1.0" encoding="utf-8"?>
            <xliff version="1.2">
              <file original="app" source-language="en" target-language="ar">
                <body>
                  <trans-unit id="only">
                    <source>Only in English</source>
                  </trans-unit>
                </body>
              </file>
            </xliff>
            """);

        var result = workspace.Lint();

        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.MissingKey &&
            diagnostic.Key == "only" &&
            diagnostic.Culture == "ar");
    }

    [Fact]
    public void NonXliffRoot_IsMalformed()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("notes.xlf", """
            <?xml version="1.0" encoding="utf-8"?>
            <notes></notes>
            """);

        var load = workspace.Load();

        Assert.Contains(load.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.MalformedFile);
        Assert.Empty(load.Documents);
    }
}
