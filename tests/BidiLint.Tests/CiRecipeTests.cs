using Xunit;

namespace BidiLint.Tests;

public class CiRecipeTests
{
    [Fact]
    public void GitHubAction_InstallsTheToolAndAnnotates()
    {
        var text = File.ReadAllText(Path.Combine(
            TestPaths.RepositoryRoot,
            ".github",
            "actions",
            "bidilint",
            "action.yml"));

        Assert.Contains("using: composite", text, StringComparison.Ordinal);
        Assert.Contains("dotnet tool install --global BidiLint", text, StringComparison.Ordinal);
        Assert.Contains("--format github", text, StringComparison.Ordinal);
        Assert.Contains("--fail-on", text, StringComparison.Ordinal);
        Assert.Contains("src/BidiLint/BidiLint.csproj", text, StringComparison.Ordinal);
    }

    [Fact]
    public void PreCommitHook_RunsBidilintOnTheRepository()
    {
        var text = File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, ".pre-commit-hooks.yaml"));

        Assert.Contains("id: bidilint", text, StringComparison.Ordinal);
        Assert.Contains("entry: bidilint", text, StringComparison.Ordinal);
        Assert.Contains("language: system", text, StringComparison.Ordinal);
        Assert.Contains("pass_filenames: false", text, StringComparison.Ordinal);
    }
}
