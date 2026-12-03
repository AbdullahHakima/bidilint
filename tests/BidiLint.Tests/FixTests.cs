using System.Text;
using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class FixTests
{
    [Fact]
    public void Fix_WrapsPlainLatinAndLeavesTheRestOfTheFile()
    {
        using var workspace = new TestWorkspace();
        var original = "{\r\n  \"other\": \"سلام\",\r\n  \"greeting\": \"استخدم ASP.NET Core اليوم\"\r\n}\r\n";
        workspace.Write("en.json", """{ "other": "Hello", "greeting": "Use ASP.NET Core today" }""");
        var path = workspace.Write("ar.json", original);

        var (code, stdout, stderr) = workspace.RunCli(".", "--fix", "--format", "json");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("Fixed 1 edit(s) in 1 file(s).", stderr, StringComparison.Ordinal);
        var updated = File.ReadAllText(path);
        Assert.Contains("\u2066ASP.NET Core\u2069", updated, StringComparison.Ordinal);
        Assert.Contains("\"other\": \"سلام\"", updated, StringComparison.Ordinal);
        Assert.Contains("\r\n", updated, StringComparison.Ordinal);
        Assert.StartsWith("{", updated, StringComparison.Ordinal);

        using var report = JsonDocument.Parse(stdout);
        Assert.Equal(0, report.RootElement.GetProperty("warnings").GetInt32());

        var second = File.ReadAllText(path);
        var again = workspace.RunCli(".", "--fix");
        Assert.Equal(ExitCodes.Ok, again.Code);
        Assert.DoesNotContain("Fixed ", again.Stderr, StringComparison.Ordinal);
        Assert.Equal(second, File.ReadAllText(path));
    }

    [Fact]
    public void CheckAndDiff_DoNotWrite()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "greeting": "Use ASP.NET Core today" }""");
        var path = workspace.Write("ar.json", """{ "greeting": "استخدم ASP.NET Core اليوم" }""");
        var before = File.ReadAllBytes(path);

        var check = workspace.RunCli(".", "--check");
        Assert.Equal(ExitCodes.Findings, check.Code);
        Assert.Contains("check: 1 edit(s)", check.Stderr, StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllBytes(path));

        var diff = workspace.RunCli(".", "--diff");
        Assert.Equal(ExitCodes.Findings, diff.Code);
        Assert.Contains("--- a/ar.json", diff.Stdout, StringComparison.Ordinal);
        Assert.Contains("+++ b/ar.json", diff.Stdout, StringComparison.Ordinal);
        Assert.Contains("\u2066ASP.NET Core\u2069", diff.Stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("UnisolatedLatin", diff.Stdout, StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [Fact]
    public void Fix_PreservesJsonEscapesAndABom()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "name": "ASP.NET" }""");
        var path = workspace.Write("ar.json", """{ "name": "مكتبة \u0041SP.NET" }""");
        var bommed = Encoding.UTF8.GetPreamble().Concat(File.ReadAllBytes(path)).ToArray();
        File.WriteAllBytes(path, bommed);

        var (code, _, stderr) = workspace.RunCli(".", "--fix");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("Fixed 1 edit(s)", stderr, StringComparison.Ordinal);
        var bytes = File.ReadAllBytes(path);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
        var text = Encoding.UTF8.GetString(bytes[3..]);
        Assert.Contains("\\u0041SP.NET", text, StringComparison.Ordinal);
        Assert.Contains("\u2066\\u0041SP.NET\u2069", text, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(text);
        Assert.Equal("مكتبة \u2066ASP.NET\u2069", document.RootElement.GetProperty("name").GetString());
    }

    [Fact]
    public void Fix_SkipsMarkupPlaceholdersAndExistingIsolates()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "html": "Click <b>OK</b> now",
              "name": "Hello {name}",
              "ready": "OK now"
            }
            """);
        var path = workspace.Write("ar.json", """
            {
              "html": "انقر <b>OK</b> الآن",
              "name": "مرحبا Hello {name}",
              "ready": "استخدم \u2066OK\u2069 الآن"
            }
            """);
        var before = File.ReadAllText(path);

        var (code, _, stderr) = workspace.RunCli(".", "--fix");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("Fixed 1 edit(s)", stderr, StringComparison.Ordinal);
        var updated = File.ReadAllText(path);
        Assert.Contains("انقر <b>OK</b> الآن", updated, StringComparison.Ordinal);
        Assert.Contains("مرحبا \u2066Hello\u2069 {name}", updated, StringComparison.Ordinal);
        Assert.Contains("استخدم \\u2066OK\\u2069 الآن", updated, StringComparison.Ordinal);
        Assert.NotEqual(before, updated);
    }

    [Fact]
    public void Fix_SkipsAnAllowlistedTermAndYaml()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("bidilint.json", """
            { "rules": { "UnisolatedLatin": { "allow": ["Hello"] } } }
            """);
        workspace.Write("json/en.json", """{ "greeting": "Hello" }""");
        var json = workspace.Write("json/ar.json", """{ "greeting": "مرحبا Hello" }""");
        workspace.Write("yaml/en.yml", "greeting: Hello\n");
        var yaml = workspace.Write("yaml/ar.yml", "greeting: مرحبا Hello\n");
        var jsonBefore = File.ReadAllBytes(json);
        var yamlBefore = File.ReadAllBytes(yaml);

        var (code, _, stderr) = workspace.RunCli(".", "--fix");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.DoesNotContain("Fixed ", stderr, StringComparison.Ordinal);
        Assert.Equal(jsonBefore, File.ReadAllBytes(json));
        Assert.Equal(yamlBefore, File.ReadAllBytes(yaml));
    }

    [Fact]
    public void Reports_IncludeTheReplacementWithoutWriting()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "greeting": "Use ASP.NET Core today" }""");
        var path = workspace.Write("ar.json", """{ "greeting": "استخدم ASP.NET Core اليوم" }""");
        var before = File.ReadAllBytes(path);

        var json = workspace.RunCli(".", "--format", "json");
        using var document = JsonDocument.Parse(json.Stdout);
        var finding = Assert.Single(document.RootElement.GetProperty("findings").EnumerateArray());
        var fix = finding.GetProperty("fix");
        Assert.Equal("Wrap in LRI..PDI", fix.GetProperty("title").GetString());
        Assert.Equal("\u2066ASP.NET Core\u2069", fix.GetProperty("replacement").GetString());

        var sarif = workspace.RunCli(".", "--format", "sarif");
        using var sarifDocument = JsonDocument.Parse(sarif.Stdout);
        var result = Assert.Single(
            sarifDocument.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray());
        var replacement = result.GetProperty("fixes")[0]
            .GetProperty("artifactChanges")[0]
            .GetProperty("replacements")[0];
        Assert.Equal(
            "\u2066ASP.NET Core\u2069",
            replacement.GetProperty("insertedContent").GetProperty("text").GetString());
        Assert.Equal(before, File.ReadAllBytes(path));
    }

    [Fact]
    public void FixAndCheckTogether_AreRejected()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "greeting": "Hello" }""");

        var (code, _, stderr) = workspace.RunCli(".", "--fix", "--check");

        Assert.Equal(ExitCodes.Usage, code);
        Assert.Contains("--fix and --check", stderr, StringComparison.Ordinal);
    }
}
