using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class PluralCategoryTests
{
    [Theory]
    [InlineData("en", "one", true)]
    [InlineData("en", "few", false)]
    [InlineData("en", "zero", false)]
    [InlineData("en", "two", false)]
    [InlineData("ar", "zero", true)]
    [InlineData("ar", "two", true)]
    [InlineData("ar", "few", true)]
    [InlineData("ar", "many", true)]
    [InlineData("he", "two", true)]
    [InlineData("he", "few", false)]
    [InlineData("fr", "many", true)]
    [InlineData("fr", "few", false)]
    [InlineData("ru", "few", true)]
    [InlineData("ru", "two", false)]
    [InlineData("ja", "one", false)]
    [InlineData("vi", "one", false)]
    [InlineData("vi", "other", true)]
    [InlineData("pt-BR", "many", true)]
    [InlineData("pt-PT", "many", true)]
    [InlineData("pt-PT", "few", false)]
    [InlineData("tg", "few", true)]
    [InlineData("tg", "others", false)]
    public void CardinalCategories_FollowCldr47(string culture, string category, bool expected)
    {
        Assert.Equal(expected, CldrCardinalCategories.IsAllowed(culture, category));
    }

    [Fact]
    public void CardinalTable_CoversCldrLocalesExceptRoot()
    {
        Assert.Equal(221, CldrCardinalTable.Masks.Count);
        Assert.False(CldrCardinalTable.Masks.ContainsKey("root"));
        Assert.True(CldrCardinalCategories.UsesOnlyOther("vi"));
        Assert.False(CldrCardinalCategories.UsesOnlyOther("en"));
        Assert.False(CldrCardinalCategories.UsesOnlyOther("tg"));
    }

    [Fact]
    public void IcuPlural_EnglishFew_PointsAtTheSelector()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "files": "{count, plural, one {# file} few {# files} other {# files}}"
            }
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Equal("en", finding.Culture);
        Assert.Equal("files", finding.Key);
        Assert.Equal(DiagnosticSeverity.Error, finding.Severity);
        Assert.Contains("\"few\"", finding.Message, StringComparison.Ordinal);
        Assert.Contains("for en", finding.Message, StringComparison.Ordinal);
        Assert.Contains("one or other", finding.Message, StringComparison.Ordinal);
        Assert.Equal("few", Slice(result, finding));
    }

    [Fact]
    public void IcuPlural_EnglishExplicitZero_IsNotACategory()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "files": "{count, plural, =0 {none} zero {none} one {# file} other {# files}}"
            }
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Equal("zero", Slice(result, finding));
        Assert.Contains("\"zero\"", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void IcuPlural_ReportsEveryIllegalCategory()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "files": "{count, plural, one {#} two {#} few {#} other {#}}"
            }
            """);

        var result = workspace.Lint();
        var findings = result.Diagnostics
            .Where(diagnostic => diagnostic.Code == DiagnosticCodes.PluralMismatch)
            .ToArray();

        Assert.Equal(
            new[] { "two", "few" },
            findings.Select(finding => Slice(result, finding)).ToArray());
    }

    [Fact]
    public void IcuPlural_FrenchManyIsLegalAndFewIsNot()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("fr.json", """
            {
              "files": "{count, plural, one {#} many {#} few {#} other {#}}"
            }
            """);

        var result = workspace.Lint("fr");
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Equal("fr", finding.Culture);
        Assert.Equal("few", Slice(result, finding));
        Assert.Contains("one, many, or other", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void IcuPlural_HebrewTwoAndArabicCategoriesAreLegal()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "files": "{count, plural, one {# file} other {# files}}"
            }
            """);
        workspace.Write("he.json", """
            {
              "files": "{count, plural, one {#} two {#} other {#}}"
            }
            """);
        workspace.Write("ar.json", """
            {
              "files": "{count, plural, zero {لا} one {ملف} two {ملفان} few {ملفات} many {ملفاً} other {ملف}}"
            }
            """);

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);
    }

    [Fact]
    public void IcuSelectOrdinal_EnglishOneTwoFewAreLegal()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "place": "{count, selectordinal, one {#st} two {#nd} few {#rd} other {#th}}"
            }
            """);

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);
    }

    [Fact]
    public void IcuPlural_NestedInsideSelect_IsChecked()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "files": "{name, select, other {{count, plural, one {#} few {#} other {#}}}}"
            }
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Equal("few", Slice(result, finding));
    }

    [Fact]
    public void IcuPlural_UnknownLanguageRejectsOnlyUnknownKeywords()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("tg.json", """
            {
              "files": "{count, plural, one {#} few {#} others {#} other {#}}"
            }
            """);

        var result = workspace.Lint("tg");
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Equal("tg", finding.Culture);
        Assert.Equal("others", Slice(result, finding));
        Assert.Contains("is not a CLDR 47 cardinal category.", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void I18Next_EnglishZeroIsAllowedAndFewIsNot()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "item_zero": "nothing",
              "item_one": "{{count}} item",
              "item_few": "{{count}} items",
              "item_other": "{{count}} items"
            }
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Equal("item_few", finding.Key);
        Assert.Contains("\"_few\"", finding.Message, StringComparison.Ordinal);
        Assert.Contains("item_few", Slice(result, finding), StringComparison.Ordinal);
        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.ExtraKey);
    }

    [Fact]
    public void I18Next_ArabicCategoriesAreLegal()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("ar.json", """
            {
              "item_zero": "لا عناصر",
              "item_one": "عنصر واحد",
              "item_two": "عنصران",
              "item_few": "{{count}} عناصر",
              "item_many": "{{count}} عنصرًا",
              "item_other": "{{count}} عنصر"
            }
            """);

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);
    }

    [Fact]
    public void I18Next_JapaneseOneIsIllegal()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("ja.json", """
            {
              "item_one": "{{count}} 個",
              "item_other": "{{count}} 個"
            }
            """);

        var result = workspace.Lint("ja");
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Equal("item_one", finding.Key);
        Assert.Contains("\"_one\"", finding.Message, StringComparison.Ordinal);
        Assert.Contains("for ja", finding.Message, StringComparison.Ordinal);
        Assert.Contains("Expected other.", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void I18Next_VietnameseLoneOtherIsAOneFormGroup()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "item_one": "{{count}} item",
              "item_other": "{{count}} items"
            }
            """);
        workspace.Write("vi.json", """
            {
              "item_other": "{{count}} mục"
            }
            """);

        var load = workspace.Load();
        var vi = Assert.Single(load.Documents, document => document.Culture == "vi");
        Assert.Equal("item", vi.Entries["item_other"].Plural!.GroupKey);

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code is DiagnosticCodes.PluralMismatch
                or DiagnosticCodes.MissingKey
                or DiagnosticCodes.ExtraKey);
    }

    [Fact]
    public void AndroidQuantities_FollowTheTargetCulture()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("res/values/strings.xml", """
            <resources>
              <plurals name="messages">
                <item quantity="one">%d message</item>
                <item quantity="zero">%d messages</item>
                <item quantity="other">%d messages</item>
              </plurals>
            </resources>
            """);
        workspace.Write("res/values-fr/strings.xml", """
            <resources>
              <plurals name="messages">
                <item quantity="one">%d message</item>
                <item quantity="many">%d messages</item>
                <item quantity="few">%d messages</item>
                <item quantity="other">%d messages</item>
              </plurals>
            </resources>
            """);
        workspace.Write("res/values-ar/strings.xml", """
            <resources>
              <plurals name="messages">
                <item quantity="zero">لا رسائل</item>
                <item quantity="one">رسالة</item>
                <item quantity="two">رسالتان</item>
                <item quantity="few">%d رسائل</item>
                <item quantity="many">%d رسالة</item>
                <item quantity="other">%d رسالة</item>
              </plurals>
            </resources>
            """);

        var result = workspace.Lint();
        var findings = result.Diagnostics
            .Where(diagnostic => diagnostic.Code == DiagnosticCodes.PluralMismatch)
            .Select(diagnostic => $"{diagnostic.Culture}:{diagnostic.Key}")
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "en:messages[zero]", "fr:messages[few]" }, findings);
        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Culture == "en" &&
            diagnostic.Message.Contains("Android plural quantity \"zero\"", StringComparison.Ordinal));
        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Culture == "fr" &&
            diagnostic.Message.Contains("one, many, or other", StringComparison.Ordinal));
    }

    [Fact]
    public void GettextNumericForms_AreNotCardinalCategories()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("locale/en/LC_MESSAGES/messages.po", """
            msgid "%n file"
            msgid_plural "%n files"
            msgstr[0] "%n file"
            msgstr[1] "%n files"
            """);
        workspace.Write("locale/ar/LC_MESSAGES/messages.po", """
            msgid "%n file"
            msgid_plural "%n files"
            msgstr[0] "لا ملفات"
            msgstr[1] "ملف"
            msgstr[2] "ملفان"
            msgstr[3] "%n ملفات"
            msgstr[4] "%n ملف"
            msgstr[5] "%n ملفات"
            """);

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);
    }

    [Fact]
    public void PluralMismatch_CanBeTurnedOffOrLowered()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "files": "{count, plural, one {# file} few {# files} other {# files}}"
            }
            """);
        workspace.Write("bidilint.json", """{ "rules": { "PluralMismatch": "warning" } }""");

        var warningRun = workspace.RunCli(".", "--format", "json");
        Assert.Equal(ExitCodes.Ok, warningRun.Code);
        using (var document = JsonDocument.Parse(warningRun.Stdout))
        {
            Assert.Equal(0, document.RootElement.GetProperty("errors").GetInt32());
            Assert.Equal(1, document.RootElement.GetProperty("warnings").GetInt32());
            Assert.Equal(
                "PluralMismatch",
                document.RootElement.GetProperty("findings")[0].GetProperty("code").GetString());
        }

        workspace.Write("bidilint.json", """{ "rules": { "PluralMismatch": "off" } }""");
        var offRun = workspace.RunCli(".", "--format", "json");
        Assert.Equal(ExitCodes.Ok, offRun.Code);
        using var offDocument = JsonDocument.Parse(offRun.Stdout);
        Assert.Equal(0, offDocument.RootElement.GetProperty("findings").GetArrayLength());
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
