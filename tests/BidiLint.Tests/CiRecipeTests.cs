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

    [Fact]
    public void GitLabRecipe_PublishesJUnit()
    {
        var text = File.ReadAllText(Path.Combine(
            TestPaths.RepositoryRoot,
            "docs",
            "ci",
            "gitlab-ci.yml"));

        Assert.Contains("dotnet tool install --global BidiLint", text, StringComparison.Ordinal);
        Assert.Contains("--format junit", text, StringComparison.Ordinal);
        Assert.Contains("--fail-on error", text, StringComparison.Ordinal);
        Assert.Contains("--output bidilint-junit.xml", text, StringComparison.Ordinal);
        Assert.Contains("junit: bidilint-junit.xml", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AzurePipelinesRecipe_UsesMsBuildOutput()
    {
        var text = File.ReadAllText(Path.Combine(
            TestPaths.RepositoryRoot,
            "docs",
            "ci",
            "azure-pipelines.yml"));

        Assert.Contains("UseDotNet@2", text, StringComparison.Ordinal);
        Assert.Contains("dotnet tool install --global BidiLint", text, StringComparison.Ordinal);
        Assert.Contains("--format msbuild", text, StringComparison.Ordinal);
        Assert.Contains("--fail-on error", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GitHubSarifRecipe_UploadsTheReport()
    {
        var text = File.ReadAllText(Path.Combine(
            TestPaths.RepositoryRoot,
            "docs",
            "ci",
            "github-sarif.yml"));

        Assert.Contains("security-events: write", text, StringComparison.Ordinal);
        Assert.Contains("dotnet tool install --global BidiLint", text, StringComparison.Ordinal);
        Assert.Contains("--format sarif", text, StringComparison.Ordinal);
        Assert.Contains("--fail-on error", text, StringComparison.Ordinal);
        Assert.Contains("--output bidilint.sarif", text, StringComparison.Ordinal);
        Assert.Contains("github/codeql-action/upload-sarif@v4", text, StringComparison.Ordinal);
        Assert.Contains("if: always()", text, StringComparison.Ordinal);
    }
}
