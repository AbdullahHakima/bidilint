using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace BidiLint.Benchmarks;

// The same 100k shape as the CI gate, generated in a temp directory so the
// repository does not store 500 JSON files. Timing starts after the files exist.
public static class BenchmarkWorkload
{
    public const int DefaultSets = 250;
    public const int DefaultEntriesPerCulture = 200;

    public static BenchmarkResult Run(int sets, int entriesPerCulture)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sets, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(entriesPerCulture, 1);

        var root = Path.Combine(Path.GetTempPath(), "bidilint-bench-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            WriteFixture(root, sets, entriesPerCulture);
            var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
            var stopwatch = Stopwatch.StartNew();
            var load = LocaleLoader.Load([root], "en", root);
            var result = Linter.Lint(load, "en");
            stopwatch.Stop();
            var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
            return new BenchmarkResult(
                result.Documents.Count,
                result.KeyCount,
                result.ErrorCount,
                result.WarningCount,
                load.Diagnostics.Count,
                stopwatch.ElapsedMilliseconds,
                allocated);
        }
        finally
        {
            try
            {
                Directory.Delete(root, recursive: true);
            }
            catch (IOException)
            {
                // The measurement already finished. A leftover temp dir is disposable.
            }
        }
    }

    private static void WriteFixture(string root, int sets, int entriesPerCulture)
    {
        for (var set = 0; set < sets; set++)
        {
            var directory = Path.Combine(root, "benchmark", $"set{set:D3}", "locales");
            Write(Path.Combine(directory, "en", "messages.json"), BuildMessages(set, entriesPerCulture, arabic: false));
            Write(Path.Combine(directory, "ar", "messages.json"), BuildMessages(set, entriesPerCulture, arabic: true));
        }
    }

    private static void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private static string BuildMessages(int set, int entriesPerCulture, bool arabic)
    {
        var builder = new StringBuilder(entriesPerCulture * 32);
        builder.Append('{');
        for (var index = 0; index < entriesPerCulture; index++)
        {
            if (index > 0) builder.Append(',');
            builder
                .Append("\"key")
                .Append(set.ToString("D3", CultureInfo.InvariantCulture))
                .Append('.')
                .Append(index.ToString("D3", CultureInfo.InvariantCulture))
                .Append("\":\"")
                .Append(arabic ? "رسالة" : "Message")
                .Append('"');
        }

        builder.Append('}');
        return builder.ToString();
    }
}

public sealed record BenchmarkResult(
    int Files,
    int Entries,
    int Errors,
    int Warnings,
    int LoadDiagnostics,
    long ElapsedMilliseconds,
    long AllocatedBytes);
