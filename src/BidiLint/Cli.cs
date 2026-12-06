using System.Diagnostics;
using System.Globalization;

namespace BidiLint;

public static class Cli
{
    public static int Run(
        string[] args,
        TextWriter stdout,
        TextWriter stderr,
        string? workingDirectory = null,
        IReadOnlyDictionary<string, string>? environment = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var parsed = CommandLineParser.Parse(args);

        if (parsed.ShowHelp)
        {
            PrintUsage(stdout);
            return ExitCodes.Ok;
        }

        if (parsed.ShowVersion)
        {
            stdout.WriteLine($"BidiLint {ToolInfo.Version} (Unicode {UnicodeInfo.Version})");
            return ExitCodes.Ok;
        }

        if (parsed.Errors.Count > 0)
        {
            PrintErrors(stderr, parsed.Errors);
            stderr.WriteLine();
            PrintUsage(stderr);
            return ExitCodes.Usage;
        }

        var options = parsed.Options!;
        var cwd = Path.GetFullPath(workingDirectory ?? Directory.GetCurrentDirectory());

        try
        {
            if (options.Explain) return Explain(options, stdout, stderr);
            if (options.Init) return Init(options, cwd, stdout, stderr);
            if (options.Watch)
                return Watch(args, options, cwd, stdout, stderr, workingDirectory, environment);

            var resolution = ConfigLoader.Resolve(
                options.ConfigPath,
                options.NoConfig,
                options.Paths,
                cwd);
            if (resolution.Errors.Count > 0)
            {
                PrintErrors(stderr, resolution.Errors);
                return ExitCodes.Usage;
            }

            var config = resolution.Config;
            var baseCulture = options.BaseCultureSpecified
                ? options.BaseCulture
                : config.BaseCulture;
            var format = options.FormatSpecified
                ? options.Format
                : config.Output.Format ?? OutputFormat.Text;
            var failOn = options.FailOnSpecified
                ? options.FailOn
                : options.Strict
                    ? FailOn.Warning
                    : config.FailOn;
            var maxWarnings = options.MaxWarnings ?? config.Output.MaxWarnings;
            var quiet = options.Quiet || config.Output.Quiet == true;
            var baselinePath = ResolveBaselinePath(options, config, cwd);
            var updateBaseline = options.UpdateBaseline;
            if (updateBaseline && baselinePath is null)
                baselinePath = Path.Combine(cwd, "bidilint-baseline.json");

            var reportPath = options.OutputPath;
            var writingReportToFile = reportPath is not null && reportPath != "-";
            var useColor = !writingReportToFile && ShouldUseColor(
                stdout,
                options.Color,
                config.Output.Color,
                environment);

            if (options.Debug)
            {
                stderr.WriteLine($"debug: config {(config.ConfigPath ?? "(none)")}");
                var maxWarningsText = maxWarnings is null
                    ? "none"
                    : maxWarnings.Value.ToString(CultureInfo.InvariantCulture);
                stderr.WriteLine(
                    $"debug: base {baseCulture}, format {FormatName(format)}, fail-on {FailOnName(failOn)}, " +
                    $"max-warnings {maxWarningsText}, baseline {(baselinePath ?? "(none)")}");
            }

            var load = LocaleLoader.Load(options.Paths, baseCulture, cwd, config);
            var result = Linter.Lint(load, baseCulture, config);

            // Never write or apply a baseline when the requested input paths or
            // base culture are invalid. This avoids publishing a partial
            // baseline from a failed run.
            var baselineReady = !load.HasInputErrors && HasCulture(load, baseCulture);
            var shouldUpdateBaseline = updateBaseline && baselineReady;
            var activeBaselinePath = updateBaseline && !baselineReady ? null : baselinePath;
            if (updateBaseline && !baselineReady)
            {
                stderr.WriteLine(
                    "error: baseline was not updated because the input paths or base culture are invalid.");
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            SuppressionProcessor.Apply(
                result,
                config,
                cwd,
                activeBaselinePath,
                shouldUpdateBaseline,
                today);

            var preview = (options.Check || options.Diff) && !options.Fix;
            var wouldFix = false;
            string? diffText = null;
            if (options.Fix || options.Diff || options.Check)
            {
                var plan = FixPlan.Create(result);
                wouldFix = plan.EditCount > 0;
                if (options.Diff)
                {
                    var diff = plan.RenderDiff(cwd);
                    if (options.Fix)
                        stderr.Write(diff);
                    else
                        diffText = diff;
                }

                if (options.Fix && wouldFix)
                {
                    var writeErrors = plan.Write();
                    if (writeErrors.Count > 0)
                    {
                        PrintErrors(stderr, writeErrors);
                        return ExitCodes.Usage;
                    }

                    stderr.WriteLine(
                        $"Fixed {plan.EditCount.ToString(CultureInfo.InvariantCulture)} edit(s) in {plan.FileCount.ToString(CultureInfo.InvariantCulture)} file(s).");
                    load = LocaleLoader.Load(options.Paths, baseCulture, cwd, config);
                    result = Linter.Lint(load, baseCulture, config);
                    SuppressionProcessor.Apply(
                        result,
                        config,
                        cwd,
                        activeBaselinePath,
                        shouldUpdateBaseline,
                        today);
                }
                else if (preview && wouldFix)
                {
                    stderr.WriteLine(
                        $"{(options.Check ? "check" : "diff")}: {plan.EditCount.ToString(CultureInfo.InvariantCulture)} edit(s) in {plan.FileCount.ToString(CultureInfo.InvariantCulture)} file(s) would change.");
                }
            }

            result.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;

            ReportOutput.Write(stdout, reportPath, cwd, writer =>
            {
                if (options.Diff && !options.Fix)
                {
                    writer.Write(diffText);
                    return;
                }

                if (format == OutputFormat.Json)
                    writer.WriteLine(Reporter.RenderJson(result));
                else if (format == OutputFormat.GitHub)
                    GitHubAnnotations.Write(result, writer, quiet);
                else if (format == OutputFormat.Sarif)
                    writer.WriteLine(SarifReporter.Render(result));
                else if (format == OutputFormat.JUnit)
                    JUnitReporter.Write(result, writer, quiet);
                else if (format == OutputFormat.MsBuild)
                    MsBuildReporter.Write(result, writer, quiet);
                else if (format == OutputFormat.Lsp)
                    LspReporter.Write(result, writer, quiet);
                else
                    Reporter.Print(result, writer, new ReporterOptions(quiet, useColor));
            });

            if (load.HasInputErrors) return ExitCodes.Input;
            if (!HasCulture(load, baseCulture)) return ExitCodes.NoInput;
            if (preview && wouldFix) return ExitCodes.Findings;
            if (result.BaselineUpdated)
            {
                // The baseline intentionally keeps eligible findings out of CI.
                // Only diagnostics that can never be baselined decide the exit
                // code of an update run.
                var remaining = result.Diagnostics
                    .Where(diagnostic => !SuppressionProcessor.IsBaselineEligible(diagnostic));
                return ShouldFail(remaining, failOn, maxWarnings)
                    ? ExitCodes.Findings
                    : ExitCodes.Ok;
            }

            return ShouldFail(result, failOn, maxWarnings)
                ? ExitCodes.Findings
                : ExitCodes.Ok;
        }
        catch (ConfigException ex)
        {
            PrintErrors(stderr, ex.Errors);
            return ExitCodes.Usage;
        }
        catch (Exception ex) when (IsBrokenPipe(ex))
        {
            // The consumer closed stdout, as in `bidilint . | head`. The lint
            // already ran; exiting 0 avoids a failure from a closed pipe.
            return ExitCodes.Ok;
        }
        catch (Exception ex)
        {
            if (options.Debug)
                stderr.WriteLine(ex);
            else
                stderr.WriteLine($"BidiLint failed: {ex.Message}");
            return ExitCodes.InternalError;
        }
    }

    internal static bool IsBrokenPipe(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is not IOException) continue;
            if (current.Message.Contains("Broken pipe", StringComparison.OrdinalIgnoreCase) ||
                current.Message.Contains("pipe has been ended", StringComparison.OrdinalIgnoreCase) ||
                current.Message.Contains("Pipe is broken", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static int Explain(CliOptions options, TextWriter stdout, TextWriter stderr)
    {
        if (options.ExplainRule is null)
        {
            stdout.WriteLine("bidilint explain <rule>");
            stdout.WriteLine();
            foreach (var rule in RuleCatalog.All.OrderBy(rule => rule.Code, StringComparer.Ordinal))
            {
                stdout.WriteLine(
                    $"{rule.Code}  {SeverityName(rule.DefaultSeverity)}  {rule.Title}");
            }

            return ExitCodes.Ok;
        }

        if (!RuleCatalog.TryGet(options.ExplainRule, out var metadata))
        {
            var suggestion = SuggestionHelper.Closest(
                options.ExplainRule,
                RuleCatalog.All.Select(rule => rule.Code));
            stderr.WriteLine(suggestion is null
                ? $"error: unknown rule {options.ExplainRule}."
                : $"error: unknown rule {options.ExplainRule}. Did you mean {suggestion}?");
            return ExitCodes.Usage;
        }

        stdout.WriteLine(metadata.Code);
        stdout.WriteLine(metadata.Title);
        stdout.WriteLine(
            $"{SeverityName(metadata.DefaultSeverity)} · {metadata.Category} · since {metadata.SinceVersion}");
        stdout.WriteLine(
            $"fixable: {(metadata.Fixable ? "yes" : "no")} · baseline: {(metadata.BaselineAllowed ? "yes" : "no")}");
        stdout.WriteLine();
        stdout.WriteLine(metadata.Description);
        return ExitCodes.Ok;
    }

    private static string SeverityName(DiagnosticSeverity severity) => severity switch
    {
        DiagnosticSeverity.Error => "error",
        DiagnosticSeverity.Warning => "warning",
        _ => "info",
    };

    private static int Watch(
        string[] args,
        CliOptions options,
        string workingDirectory,
        TextWriter stdout,
        TextWriter stderr,
        string? runDirectory,
        IReadOnlyDictionary<string, string>? environment)
    {
        var forwarded = args.Where(arg => arg != "--watch").ToArray();
        using var waiter = new FileChangeWaiter(options.Paths, workingDirectory, options.OutputPath);
        using var cancellation = new CancellationTokenSource();
        void Cancel(object? sender, ConsoleCancelEventArgs eventArgs)
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        }

        Console.CancelKeyPress += Cancel;
        try
        {
            return WatchLoop.Run(
                () => Run(forwarded, stdout, stderr, runDirectory, environment),
                waiter,
                stdout,
                cancellation.Token);
        }
        finally
        {
            Console.CancelKeyPress -= Cancel;
        }
    }

    private static int Init(
        CliOptions options,
        string workingDirectory,
        TextWriter stdout,
        TextWriter stderr)
    {
        var path = options.ConfigPath is null
            ? Path.Combine(workingDirectory, ConfigLoader.FileName)
            : ResolvePath(options.ConfigPath, workingDirectory);
        if (Directory.Exists(path)) path = Path.Combine(path, ConfigLoader.FileName);

        try
        {
            ConfigLoader.WriteStarter(path);
            stdout.WriteLine($"Created {DisplayPath(workingDirectory, path)}");
            return ExitCodes.Ok;
        }
        catch (ConfigException ex)
        {
            PrintErrors(stderr, ex.Errors);
            return ExitCodes.Usage;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            PrintErrors(stderr, new[] { $"Cannot write config file {path}: {ex.Message}" });
            return ExitCodes.Usage;
        }
    }

    private static string? ResolveBaselinePath(
        CliOptions options,
        LintConfig config,
        string workingDirectory)
    {
        if (options.NoBaseline) return null;
        if (options.BaselinePath is not null)
            return ResolvePath(options.BaselinePath, workingDirectory);
        return config.BaselinePath;
    }

    private static string ResolvePath(string path, string workingDirectory)
    {
        try
        {
            return Path.IsPathRooted(path)
                ? Path.GetFullPath(path)
                : Path.GetFullPath(Path.Combine(workingDirectory, path));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new ConfigException($"Invalid path \"{path}\": {ex.Message}");
        }
    }

    private static bool ShouldUseColor(
        TextWriter stdout,
        bool? cliColor,
        bool? configColor,
        IReadOnlyDictionary<string, string>? environment)
    {
        if (!ReferenceEquals(stdout, Console.Out)) return false;
        if (Console.IsOutputRedirected) return false;

        var noColor = environment is null
            ? Environment.GetEnvironmentVariable("NO_COLOR") is not null
            : environment.ContainsKey("NO_COLOR");

        return ColorDecision(cliColor, configColor, noColor);
    }

    internal static bool ColorDecision(
        bool? cliColor,
        bool? configColor,
        bool noColorEnvironment) =>
        !noColorEnvironment && (cliColor ?? configColor ?? true);

    private static bool ShouldFail(LintResult result, FailOn failOn, int? maxWarnings) =>
        ShouldFail(result.Diagnostics, failOn, maxWarnings);

    private static bool ShouldFail(
        IEnumerable<Diagnostic> diagnostics,
        FailOn failOn,
        int? maxWarnings)
    {
        var errors = 0;
        var warnings = 0;
        foreach (var diagnostic in diagnostics)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error) errors++;
            else if (diagnostic.Severity == DiagnosticSeverity.Warning) warnings++;
        }

        if (maxWarnings is not null && warnings > maxWarnings.Value) return true;

        return failOn switch
        {
            FailOn.None => false,
            FailOn.Warning => errors > 0 || warnings > 0,
            _ => errors > 0,
        };
    }

    private static bool HasCulture(LoadResult load, string culture) =>
        load.Documents.Any(document =>
            string.Equals(document.Culture, culture, StringComparison.OrdinalIgnoreCase));

    private static void PrintErrors(TextWriter writer, IEnumerable<string> errors)
    {
        foreach (var error in errors)
            writer.WriteLine($"error: {error}");
    }

    private static string DisplayPath(string workingDirectory, string path) =>
        Path.GetRelativePath(workingDirectory, path).Replace('\\', '/');

    private static string FormatName(OutputFormat format) => format switch
    {
        OutputFormat.Json => "json",
        OutputFormat.GitHub => "github",
        OutputFormat.Sarif => "sarif",
        OutputFormat.JUnit => "junit",
        OutputFormat.MsBuild => "msbuild",
        OutputFormat.Lsp => "lsp",
        _ => "text",
    };

    private static string FailOnName(FailOn failOn) => failOn switch
    {
        FailOn.Warning => "warning",
        FailOn.None => "none",
        _ => "error",
    };

    private static void PrintUsage(TextWriter writer)
    {
        writer.WriteLine("BidiLint — lint localization files for bidi (bidirectional text) pitfalls.");
        writer.WriteLine();
        writer.WriteLine("Usage: bidilint <path> [<path>...] [options]");
        writer.WriteLine("       bidilint --init [--config <file>]");
        writer.WriteLine("       bidilint explain [<rule>]");
        writer.WriteLine();
        writer.WriteLine("  <path>              Folder or file to lint. May be repeated.");
        writer.WriteLine("  --base <culture>    Base culture other cultures are compared against (default: en).");
        writer.WriteLine("  --format text|json|github|sarif|junit|msbuild|lsp");
        writer.WriteLine("                      Output format. Defaults to text.");
        writer.WriteLine("  --fail-on <level>   error (default), warning, or none.");
        writer.WriteLine("  --strict            Alias for --fail-on warning.");
        writer.WriteLine("  --max-warnings <n>  Fail when the warning count exceeds n.");
        writer.WriteLine("  --quiet             Print only errors in text output.");
        writer.WriteLine("  --color             Force color on a terminal.");
        writer.WriteLine("  --no-color          Disable color; NO_COLOR is also honored.");
        writer.WriteLine("  --config <file>     Use a specific bidilint.json.");
        writer.WriteLine("  --no-config         Ignore config discovery and use defaults.");
        writer.WriteLine("  --init              Write a documented bidilint.json starter file.");
        writer.WriteLine("  --baseline <file>   Apply a baseline of accepted findings.");
        writer.WriteLine("  --update-baseline   Rewrite the baseline from current findings.");
        writer.WriteLine("  --no-baseline       Ignore a configured baseline.");
        writer.WriteLine("  --fix               Wrap plain-text unisolated Latin runs in LRI..PDI and re-lint.");
        writer.WriteLine("  --diff              Print a unified diff of those edits without writing.");
        writer.WriteLine("  --check             Exit with code 4 when a safe fix would change a file.");
        writer.WriteLine("  --output <path>     Write the report to a file. Use - for standard output.");
        writer.WriteLine("  --watch             Re-lint when a file under the path changes. Ctrl+C stops.");
        writer.WriteLine("  --debug             Print config details and full exceptions.");
        writer.WriteLine("  --help              Show this help.");
        writer.WriteLine("  --version           Show the version.");
        writer.WriteLine();
        writer.WriteLine("Formats: JSON, YAML, .resx, Android XML, Apple .strings/.xcstrings, gettext, ARB, XLIFF, Java .properties, Qt .ts, Fluent .ftl.");
        writer.WriteLine("Config: bidilint.json (JSONC), discovered upward from the target path.");
        writer.WriteLine("Exit codes: 0 clean · 1 usage/config · 2 input/path · 3 no locale files or base missing ·");
        writer.WriteLine("            4 findings · 5 internal error.");
    }
}

public static class ExitCodes
{
    public const int Ok = 0;
    public const int Usage = 1;
    public const int Input = 2;
    public const int NoInput = 3;
    public const int Findings = 4;
    public const int InternalError = 5;
}
