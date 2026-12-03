using BidiLint.Benchmarks;
using Xunit;

namespace BidiLint.Tests;

public class BenchmarkProjectTests
{
    [Fact]
    public void SmallFixture_LoadsEveryEntryWithoutFindings()
    {
        var result = BenchmarkWorkload.Run(sets: 2, entriesPerCulture: 3);

        Assert.Equal(4, result.Files);
        Assert.Equal(12, result.Entries);
        Assert.Equal(0, result.Errors);
        Assert.Equal(0, result.Warnings);
        Assert.Equal(0, result.LoadDiagnostics);
        Assert.True(result.ElapsedMilliseconds >= 0);
        Assert.True(result.AllocatedBytes >= 0);
    }
}
