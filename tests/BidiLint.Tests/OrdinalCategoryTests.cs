using Xunit;

namespace BidiLint.Tests;

public class OrdinalCategoryTests
{
    [Theory]
    [InlineData("en", "one", true)]
    [InlineData("en", "two", true)]
    [InlineData("en", "few", true)]
    [InlineData("en", "many", false)]
    [InlineData("en", "zero", false)]
    [InlineData("ar", "one", false)]
    [InlineData("ar", "other", true)]
    [InlineData("fr", "one", true)]
    [InlineData("fr", "two", false)]
    [InlineData("cy", "zero", true)]
    [InlineData("cy", "many", true)]
    [InlineData("tg", "few", true)]
    [InlineData("tg", "others", false)]
    public void OrdinalCategories_FollowCldr47(string culture, string category, bool expected)
    {
        Assert.Equal(expected, CldrOrdinalCategories.IsAllowed(culture, category));
    }

    [Fact]
    public void OrdinalTable_CoversCldrLocalesExceptRoot()
    {
        Assert.Equal(105, CldrOrdinalTable.Masks.Count);
        Assert.False(CldrOrdinalTable.Masks.ContainsKey("root"));
    }

    [Fact]
    public void IcuSelectOrdinal_EnglishMany_PointsAtTheSelector()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "place": "{count, selectordinal, one {#st} two {#nd} few {#rd} many {#th} other {#th}}"
            }
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Contains("ICU ordinal category \"many\"", finding.Message, StringComparison.Ordinal);
        Assert.Contains("for en", finding.Message, StringComparison.Ordinal);
        Assert.Contains("one, two, few, or other", finding.Message, StringComparison.Ordinal);
        Assert.Equal("many", Slice(result, finding));
    }

    [Fact]
    public void IcuSelectOrdinal_ArabicOneIsIllegal()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "place": "{count, selectordinal, one {#st} two {#nd} few {#rd} other {#th}}"
            }
            """);
        workspace.Write("ar.json", """
            {
              "place": "{count, selectordinal, one {الأول} other {الـ #}}"
            }
            """);

        var result = workspace.Lint();
        var finding = Assert.Single(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);

        Assert.Equal("ar", finding.Culture);
        Assert.Equal("one", Slice(result, finding));
        Assert.Contains("Expected other.", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void IcuSelectOrdinal_ExplicitValueIsNotACategory()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "place": "{count, selectordinal, =1 {first} one {#st} two {#nd} few {#rd} other {#th}}"
            }
            """);

        var result = workspace.Lint();

        Assert.DoesNotContain(result.Diagnostics, diagnostic =>
            diagnostic.Code == DiagnosticCodes.PluralMismatch);
    }

    [Fact]
    public void IcuPlural_EnglishFewStaysACardinalMismatch()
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

        Assert.Contains("ICU plural category \"few\"", finding.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("ordinal", finding.Message, StringComparison.OrdinalIgnoreCase);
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
