using Xunit;

namespace BidiLint.Tests;

public class ExplainTests
{
    [Fact]
    public void Explain_PrintsOneRule()
    {
        using var workspace = new TestWorkspace();
        var (code, stdout, stderr) = workspace.RunCli("explain", "UnisolatedLatin");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Equal("", stderr);
        Assert.Contains("UnisolatedLatin", stdout, StringComparison.Ordinal);
        Assert.Contains("warning", stdout, StringComparison.Ordinal);
        Assert.Contains("baseline: yes", stdout, StringComparison.Ordinal);
        Assert.Contains("fixable: yes", stdout, StringComparison.Ordinal);
        Assert.Contains("LRI..PDI", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void Explain_ListsEveryRuleWhenNoCodeIsGiven()
    {
        using var workspace = new TestWorkspace();
        var (code, stdout, _) = workspace.RunCli("explain");

        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("MissingKey  error", stdout, StringComparison.Ordinal);
        Assert.Contains("ArabicPunctuation  warning", stdout, StringComparison.Ordinal);
    }

    [Fact]
    public void Explain_SuggestsACloseRuleCode()
    {
        using var workspace = new TestWorkspace();
        var (code, _, stderr) = workspace.RunCli("explain", "MissingKeys");

        Assert.Equal(ExitCodes.Usage, code);
        Assert.Contains("Did you mean MissingKey?", stderr, StringComparison.Ordinal);
    }
}
