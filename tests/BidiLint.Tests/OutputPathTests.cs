using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class OutputPathTests
{
    [Fact]
    public void OutputFile_WritesJsonWhenTheDirectoryExists()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا" }""");
        Directory.CreateDirectory(Path.Combine(workspace.Root, "out"));

        var (code, stdout, _) = workspace.RunCli(".", "--format", "json", "--output", "out/report.json");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Equal("", stdout);
        var json = File.ReadAllText(Path.Combine(workspace.Root, "out", "report.json"));
        using var document = JsonDocument.Parse(json);
        Assert.Equal(0, document.RootElement.GetProperty("findings").GetArrayLength());
        Assert.Equal("BidiLint", document.RootElement.GetProperty("tool").GetString());
        Assert.False(File.Exists(Path.Combine(workspace.Root, "out", "report.json.bidilint-tmp")));
    }

    [Fact]
    public void Dash_KeepsStandardOutput()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا" }""");

        var (code, stdout, _) = workspace.RunCli(".", "--format", "text", "--output", "-");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("BidiLint", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingDirectory_IsAUsageError()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");

        var (code, stdout, stderr) = workspace.RunCli(".", "--output", "missing/report.txt");

        Assert.Equal(ExitCodes.Usage, code);
        Assert.Equal("", stdout);
        Assert.Contains("directory does not exist", stderr, StringComparison.Ordinal);
    }
}
