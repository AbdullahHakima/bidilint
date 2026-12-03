using Xunit;

namespace BidiLint.Tests;

public class ParallelLoadTests
{
    [Fact]
    public void ManyFiles_AllLoadAndMalformedFilesStayInPathOrder()
    {
        using var workspace = new TestWorkspace();
        for (var index = 0; index < 20; index++)
        {
            workspace.Write($"pack{index:D2}/en.json", $$"""{ "k": "Hello {{index}}" }""");
            workspace.Write($"pack{index:D2}/ar.json", $$"""{ "k": "مرحبا {{index}}" }""");
        }

        workspace.Write("broken/b/en.json", "{");
        workspace.Write("broken/a/en.json", "{");

        var load = workspace.Load();
        var result = Linter.Lint(load, "en");

        Assert.Equal(40, result.KeyCount);
        Assert.Equal(40, result.Documents.Count);
        var malformed = load.Diagnostics
            .Where(diagnostic => diagnostic.Code == DiagnosticCodes.MalformedFile)
            .ToList();
        Assert.Equal(2, malformed.Count);
        Assert.True(
            string.Compare(malformed[0].FilePath, malformed[1].FilePath, StringComparison.Ordinal) < 0,
            $"{malformed[0].FilePath} should be reported before {malformed[1].FilePath}.");
        Assert.EndsWith($"{Path.DirectorySeparatorChar}a{Path.DirectorySeparatorChar}en.json", malformed[0].FilePath);
    }
}
