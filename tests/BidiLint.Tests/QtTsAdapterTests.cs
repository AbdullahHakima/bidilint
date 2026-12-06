using Xunit;

namespace BidiLint.Tests;

public class QtTsAdapterTests
{
    [Fact]
    public void SourceAndTranslation_AreComparedInOneFile()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("i18n/app_ar.ts", """
            <?xml version="1.0" encoding="utf-8"?>
            <TS version="2.1" sourcelanguage="en" language="ar">
              <context>
                <name>Main</name>
                <message>
                  <source>Hello {0}</source>
                  <translation>مرحبا</translation>
                </message>
                <message>
                  <source>Old</source>
                  <translation type="obsolete">قديم</translation>
                </message>
              </context>
            </TS>
            """);
        workspace.Write("i18n/widget.ts", "export const label = 'Hello';\n");

        var result = workspace.Lint();

        Assert.Contains(result.Documents, document => document.Culture == "en" && document.Format == LocaleFormat.QtTs);
        Assert.Contains(result.Documents, document => document.Culture == "ar" && document.Format == LocaleFormat.QtTs);
        Assert.Contains(
            result.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.PlaceholderMismatch && diagnostic.Key == "Main/Hello {0}");
        Assert.DoesNotContain(
            result.Diagnostics,
            diagnostic => diagnostic.Key != null && diagnostic.Key.Contains("Old", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.MalformedFile);
    }

    [Fact]
    public void NumerusForms_ArePaired()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("counts.ts", """
            <?xml version="1.0"?>
            <TS sourcelanguage="en" language="ar">
              <context>
                <name>Main</name>
                <message numerus="yes">
                  <source>%n items</source>
                  <translation>
                    <numerusform>%n عنصر</numerusform>
                    <numerusform>%n عناصر</numerusform>
                  </translation>
                </message>
              </context>
            </TS>
            """);

        var load = workspace.Load();
        var arabic = Assert.Single(load.Documents, document => document.Culture == "ar");
        Assert.Equal(2, arabic.Entries.Count);
        Assert.Contains("Main/%n items[0]", arabic.Entries.Keys);
        Assert.Contains("Main/%n items[1]", arabic.Entries.Keys);
    }

    [Fact]
    public void BrokenTs_IsMalformed()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("app.ts", "<TS><context></TS>\n");

        var load = workspace.Load();

        Assert.Contains(load.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.MalformedFile);
        Assert.Empty(load.Documents);
    }
}
