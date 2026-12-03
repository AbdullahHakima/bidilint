namespace BidiLint;

// The line format MSBuild and Visual Studio use to jump to a diagnostic.
// file(line,col): warning CODE: message
internal static class MsBuildReporter
{
    public static void Write(LintResult result, TextWriter writer, bool quiet)
    {
        foreach (var diagnostic in result.Diagnostics.OrderBy(d => d, DiagnosticOrder.ByLocation))
        {
            if (quiet && diagnostic.Severity != DiagnosticSeverity.Error) continue;
            writer.WriteLine(Format(result, diagnostic));
        }
    }

    public static string Format(LintResult result, Diagnostic diagnostic)
    {
        var path = string.IsNullOrEmpty(diagnostic.FilePath)
            ? "BidiLint"
            : Path.GetRelativePath(result.WorkingDirectory, diagnostic.FilePath).Replace('\\', '/');
        var location = diagnostic.Span is { } span
            ? $"{path}({span.Start.Line},{span.Start.Column})"
            : path;
        var category = diagnostic.Severity switch
        {
            DiagnosticSeverity.Error => "error",
            DiagnosticSeverity.Warning => "warning",
            _ => "info",
        };
        var key = diagnostic.Key is null ? "" : $" [{diagnostic.Key}]";
        return $"{location}: {category} {diagnostic.Code}: {diagnostic.Message}{key}";
    }
}
