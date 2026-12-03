using System.Globalization;
using BidiLint.Benchmarks;

var sets = BenchmarkWorkload.DefaultSets;
var entries = BenchmarkWorkload.DefaultEntriesPerCulture;
int? budgetMs = null;

for (var index = 0; index < args.Length; index++)
{
    var arg = args[index];
    if (arg is "--help" or "-h")
    {
        Console.WriteLine("BidiLint.Benchmarks — time discovery, parsing, and linting.");
        Console.WriteLine();
        Console.WriteLine("  --sets <n>         Resource sets. Default 250.");
        Console.WriteLine("  --entries <n>      Keys per culture file. Default 200.");
        Console.WriteLine("  --budget-ms <n>    Exit 1 when the timed section exceeds n milliseconds.");
        Console.WriteLine("  --help             Show this help.");
        return 0;
    }

    if (!TryReadInt(args, ref index, arg, out var value))
        return 2;

    if (arg is "--sets" or "--entries" or "--budget-ms" ||
        arg.StartsWith("--sets=", StringComparison.Ordinal) ||
        arg.StartsWith("--entries=", StringComparison.Ordinal) ||
        arg.StartsWith("--budget-ms=", StringComparison.Ordinal))
    {
        if (arg.StartsWith("--sets", StringComparison.Ordinal)) sets = value;
        else if (arg.StartsWith("--entries", StringComparison.Ordinal)) entries = value;
        else budgetMs = value;
        continue;
    }

    Console.Error.WriteLine($"Unknown option: {arg}");
    return 2;
}

if (sets < 1 || entries < 1 || budgetMs is < 1)
{
    Console.Error.WriteLine("--sets, --entries, and --budget-ms require a positive integer.");
    return 2;
}

var result = BenchmarkWorkload.Run(sets, entries);
Console.WriteLine(
    string.Create(
        CultureInfo.InvariantCulture,
        $"files: {result.Files}"));
Console.WriteLine(
    string.Create(
        CultureInfo.InvariantCulture,
        $"entries: {result.Entries}"));
Console.WriteLine(
    string.Create(
        CultureInfo.InvariantCulture,
        $"errors: {result.Errors}"));
Console.WriteLine(
    string.Create(
        CultureInfo.InvariantCulture,
        $"warnings: {result.Warnings}"));
Console.WriteLine(
    string.Create(
        CultureInfo.InvariantCulture,
        $"loadDiagnostics: {result.LoadDiagnostics}"));
Console.WriteLine(
    string.Create(
        CultureInfo.InvariantCulture,
        $"elapsedMs: {result.ElapsedMilliseconds}"));
Console.WriteLine(
    string.Create(
        CultureInfo.InvariantCulture,
        $"allocatedBytes: {result.AllocatedBytes}"));

if (result.LoadDiagnostics != 0 || result.Errors != 0 || result.Warnings != 0)
    return 1;
if (budgetMs is not null && result.ElapsedMilliseconds > budgetMs.Value)
    return 1;
return 0;

static bool TryReadInt(string[] args, ref int index, string arg, out int value)
{
    var name = arg;
    string? text = null;
    var equals = arg.IndexOf('=');
    if (equals >= 0)
    {
        name = arg[..equals];
        text = arg[(equals + 1)..];
    }
    else if (arg is "--sets" or "--entries" or "--budget-ms")
    {
        if (index + 1 >= args.Length)
        {
            Console.Error.WriteLine($"Option {arg} requires a value.");
            value = 0;
            return false;
        }

        text = args[++index];
    }

    if (text is not null && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value))
        return true;

    if (text is not null)
    {
        Console.Error.WriteLine($"Option {name} requires a positive integer, but found {text}.");
        value = 0;
        return false;
    }

    value = 0;
    return true;
}
