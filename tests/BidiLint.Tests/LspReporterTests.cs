using System.Text.Json;
using Xunit;

namespace BidiLint.Tests;

public class LspReporterTests
{
    [Fact]
    public void LspFormat_EmitsZeroBasedPublishDiagnostics()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """
            {
              "hello": "Hello"
            }
            """);
        workspace.Write("ar.json", """
            {
              "hello": "مرحبا",
              "extra": "زائد"
            }
            """);

        var (code, stdout, _) = workspace.RunCli(".", "--format", "lsp");

        Assert.Equal(ExitCodes.Ok, code);
        var lines = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);

        using var ar = JsonDocument.Parse(lines.Single(line => line.Contains("ar.json", StringComparison.Ordinal)));
        var root = ar.RootElement;
        Assert.Equal("2.0", root.GetProperty("jsonrpc").GetString());
        Assert.Equal("textDocument/publishDiagnostics", root.GetProperty("method").GetString());
        var diagnostic = Assert.Single(root.GetProperty("params").GetProperty("diagnostics").EnumerateArray());
        Assert.Equal("ExtraKey", diagnostic.GetProperty("code").GetString());
        Assert.Equal(2, diagnostic.GetProperty("severity").GetInt32());
        Assert.Equal("bidilint", diagnostic.GetProperty("source").GetString());
        Assert.Equal(2, diagnostic.GetProperty("range").GetProperty("start").GetProperty("line").GetInt32());
        Assert.True(diagnostic.GetProperty("range").GetProperty("start").GetProperty("character").GetInt32() >= 0);
        Assert.StartsWith("file://", root.GetProperty("params").GetProperty("uri").GetString(), StringComparison.Ordinal);

        using var en = JsonDocument.Parse(lines.Single(line => line.Contains("en.json", StringComparison.Ordinal)));
        Assert.Equal(0, en.RootElement.GetProperty("params").GetProperty("diagnostics").GetArrayLength());
    }

    [Fact]
    public void ConfigFormat_SelectsLsp()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "a": "A" }""");
        workspace.Write("ar.json", """{ "a": "أ" }""");
        workspace.Write("bidilint.json", """{ "output": { "format": "lsp" } }""");

        var (code, stdout, _) = workspace.RunCli(".");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("textDocument/publishDiagnostics", stdout, StringComparison.Ordinal);
    }
}
