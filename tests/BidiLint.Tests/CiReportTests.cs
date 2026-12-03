using System.Xml.Linq;
using Xunit;

namespace BidiLint.Tests;

public class CiReportTests
{
    [Fact]
    public void JUnit_CleanRunIsOnePassingCase()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا" }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "junit");

        Assert.Equal(ExitCodes.Ok, code);
        var suite = XDocument.Parse(stdout).Root!.Element("testsuite")!;
        Assert.Equal("1", suite.Attribute("tests")!.Value);
        Assert.Equal("0", suite.Attribute("failures")!.Value);
        Assert.Equal("lint", suite.Element("testcase")!.Attribute("name")!.Value);
    }

    [Fact]
    public void JUnit_WarningIsAFailureAndTextIsEscaped()
    {
        var result = new LintResult { WorkingDirectory = "/work" };
        result.Diagnostics.Add(new Diagnostic(
            DiagnosticCodes.ExtraKey,
            DiagnosticSeverity.Warning,
            "a < b & c",
            "/work/ar.json",
            Key: "extra"));

        using var writer = new StringWriter();
        JUnitReporter.Write(result, writer, quiet: false);
        var suite = XDocument.Parse(writer.ToString()).Root!.Element("testsuite")!;
        var failure = suite.Element("testcase")!.Element("failure")!;
        Assert.Equal("ExtraKey", failure.Attribute("type")!.Value);
        Assert.Equal("a < b & c", failure.Attribute("message")!.Value);
        Assert.Contains("a &lt; b &amp; c", writer.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void MsBuild_UsesFileLineAndSeverity()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "a": "A" }""");
        workspace.Write("ar.json", """{ "a": "أ", "extra": "زائد" }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "msbuild");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("ar.json", stdout, StringComparison.Ordinal);
        Assert.Contains(": warning ExtraKey:", stdout, StringComparison.Ordinal);
        Assert.Contains("[extra]", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void MsBuild_QuietOmitsWarnings()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "a": "A", "b": "B" }""");
        workspace.Write("ar.json", """{ "a": "أ", "extra": "زائد" }""");

        var (_, stdout, _) = workspace.RunCli(".", "--format", "msbuild", "--quiet");

        Assert.Contains(": error MissingKey:", stdout, StringComparison.Ordinal);
        Assert.DoesNotContain("ExtraKey", stdout, StringComparison.Ordinal);
    }
}
