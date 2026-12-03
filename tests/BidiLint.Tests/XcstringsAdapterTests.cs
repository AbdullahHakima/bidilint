using Xunit;

namespace BidiLint.Tests;

public class XcstringsAdapterTests
{
    [Fact]
    public void StringCatalog_ComparesLocalizationsAndReportsADroppedPlaceholder()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("Localizable.xcstrings", """
            {
              "sourceLanguage": "en",
              "strings": {
                "greeting": {
                  "localizations": {
                    "en": { "stringUnit": { "state": "translated", "value": "Hello {0}" } },
                    "ar": { "stringUnit": { "state": "translated", "value": "مرحبا" } }
                  }
                },
                "home": {
                  "localizations": {
                    "en": { "stringUnit": { "state": "translated", "value": "Home" } },
                    "ar": { "stringUnit": { "state": "translated", "value": "الرئيسية" } }
                  }
                }
              },
              "version": "1.0"
            }
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PlaceholderMismatch);

        Assert.Equal("greeting", finding.Key);
        Assert.Equal("ar", finding.Culture);
        var load = workspace.Load();
        Assert.Equal("Localizable", Assert.Single(load.Documents, document => document.Culture == "en").ResourceSet);
        Assert.Equal("الرئيسية", Assert.Single(load.Documents, document => document.Culture == "ar").Entries["home"].Value);
    }

    [Fact]
    public void PluralVariations_ArePairedInsteadOfExtraKeys()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("Localizable.xcstrings", """
            {
              "sourceLanguage": "en",
              "strings": {
                "items": {
                  "localizations": {
                    "en": {
                      "variations": {
                        "plural": {
                          "one": { "stringUnit": { "state": "translated", "value": "%lld item" } },
                          "other": { "stringUnit": { "state": "translated", "value": "%lld items" } }
                        }
                      }
                    },
                    "ar": {
                      "variations": {
                        "plural": {
                          "zero": { "stringUnit": { "state": "translated", "value": "لا عناصر" } },
                          "one": { "stringUnit": { "state": "translated", "value": "عنصر" } },
                          "two": { "stringUnit": { "state": "translated", "value": "عنصران" } },
                          "few": { "stringUnit": { "state": "translated", "value": "%lld عناصر" } },
                          "many": { "stringUnit": { "state": "translated", "value": "%lld عنصرًا" } },
                          "other": { "stringUnit": { "state": "translated", "value": "%lld عنصر" } }
                        }
                      }
                    }
                  }
                }
              },
              "version": "1.0"
            }
            """);

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.ExtraKey);
        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);
    }

    [Fact]
    public void SourceOnlyCatalog_LoadsTheSourceCulture()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("Localizable.xcstrings", """
            {
              "sourceLanguage": "en",
              "strings": {
                "only": {
                  "localizations": {
                    "en": { "stringUnit": { "state": "translated", "value": "Only English" } }
                  }
                }
              },
              "version": "1.0"
            }
            """);

        var load = workspace.Load();

        Assert.Single(load.Documents);
        Assert.Equal("en", load.Documents[0].Culture);
    }

    [Fact]
    public void MalformedCatalog_IsReported()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("Localizable.xcstrings", """{ "strings": """);

        var load = workspace.Load();

        Assert.Contains(load.Diagnostics, diagnostic => diagnostic.Code == DiagnosticCodes.MalformedFile);
        Assert.Empty(load.Documents);
    }
}
