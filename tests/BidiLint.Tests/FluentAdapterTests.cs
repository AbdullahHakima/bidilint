using Xunit;

namespace BidiLint.Tests;

public class FluentAdapterTests
{
    [Fact]
    public void Messages_ComparePlaceablesAcrossCultures()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("locales/en/app.ftl", """
            # greeting
            hello = Hello { $name }
                .tooltip = Hi
            """);
        workspace.Write("locales/ar/app.ftl", """
            hello = مرحبا
                .tooltip = أهلا
            """);

        var result = workspace.Lint();

        Assert.Contains(
            result.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.PlaceholderMismatch && diagnostic.Key == "hello");
        Assert.All(
            result.Documents.Where(document => document.Format == LocaleFormat.Fluent),
            document => Assert.Equal("locales/app.ftl", document.ResourceSet));
        Assert.Contains(
            result.Documents.SelectMany(document => document.Entries.Values),
            entry => entry.Key == "hello.tooltip" && entry.Document.Culture == "en" && entry.Value == "Hi");
    }

    [Fact]
    public void SelectVariants_AreSeparateKeys()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.ftl", """
            count = { $count ->
                [one] one
               *[other] { $count } items
            }
            """);
        workspace.Write("ar.ftl", """
            count = { $count ->
               *[other] { $count } عناصر
            }
            """);

        var result = workspace.Lint();

        Assert.Contains(
            result.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.MissingKey && diagnostic.Key == "count[one]");
        var other = result.Documents
            .Single(document => document.Culture == "en")
            .Entries["count[other]"];
        Assert.Equal("{count} items", other.Value);
    }

    [Fact]
    public void SelectWithoutVariants_IsMalformed()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.ftl", "count = { $count ->\n}\n");

        var load = workspace.Load();

        Assert.Contains(
            load.Diagnostics,
            diagnostic => diagnostic.Code == DiagnosticCodes.MalformedFile &&
                diagnostic.Message.Contains("no variants", StringComparison.Ordinal));
        Assert.Empty(load.Documents[0].Entries);
    }
}
