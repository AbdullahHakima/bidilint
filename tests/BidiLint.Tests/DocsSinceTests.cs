using Xunit;

namespace BidiLint.Tests;

public class DocsSinceTests
{
    [Fact]
    public void ReadmeIndexesEveryReleaseSince072()
    {
        var readme = File.ReadAllText(Path.Combine(TestPaths.RepositoryRoot, "README.md"));
        string[] required =
        [
            "## Since 0.7.2",
            "gettext `.po`",
            "were already supported",
            "0.7.3",
            "PluralMismatch",
            "0.7.4",
            "placeholderDialectOverrides",
            "0.7.5",
            "selectordinal",
            "0.7.6",
            "--format github",
            "0.7.7",
            "SARIF 2.1.0",
            "0.7.8",
            "MarkupMismatch",
            "0.7.9",
            "UntranslatedValue",
            "0.7.10",
            "WhitespaceDrift",
            "0.7.11",
            "glossary",
            "0.7.12",
            "0.7.13",
            "--format junit",
            "0.7.14",
            "XLIFF",
            "0.7.15",
            "pre-commit",
            "0.7.16",
            ".xcstrings",
            "0.7.17",
            "YAML",
            "0.7.18",
            "--fix",
            "0.7.19",
            "in parallel",
            "0.7.20",
            "BidiLint.Benchmarks",
            "0.7.21",
            "--output <path>",
            "0.7.22",
            "docs/ci",
            "0.7.23",
            "`fix`",
        ];

        foreach (var snippet in required)
            Assert.Contains(snippet, readme, StringComparison.Ordinal);
    }
}
