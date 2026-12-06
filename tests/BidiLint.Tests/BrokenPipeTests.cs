using System.Text;
using Xunit;

namespace BidiLint.Tests;

public class BrokenPipeTests
{
    [Fact]
    public void ClosedStdout_ExitsCleanly()
    {
        using var workspace = new TestWorkspace();
        workspace.Write("en.json", """{ "hello": "Hello" }""");
        workspace.Write("ar.json", """{ "hello": "مرحبا" }""");

        var stdout = new BrokenPipeWriter();
        var stderr = new StringWriter();
        var code = Cli.Run(new[] { "." }, stdout, stderr, workspace.Root);

        Assert.Equal(ExitCodes.Ok, code);
        Assert.DoesNotContain("BidiLint failed", stderr.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void OtherIoExceptions_StayInternalErrors()
    {
        Assert.False(Cli.IsBrokenPipe(new IOException("disk full")));
        Assert.True(Cli.IsBrokenPipe(new IOException("Broken pipe")));
        Assert.True(Cli.IsBrokenPipe(new IOException("The pipe has been ended.")));
    }

    private sealed class BrokenPipeWriter : TextWriter
    {
        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value) => throw new IOException("Broken pipe");

        public override void Write(string? value) => throw new IOException("Broken pipe");

        public override void WriteLine(string? value) => throw new IOException("Broken pipe");
    }
}
