namespace BidiLint;

// GitHub Actions workflow commands. Property values escape comma and colon
// as well as percent and newlines; the message escapes percent and newlines.
// https://docs.github.com/en/actions/reference/workflow-commands-for-github-actions
internal static class GitHubAnnotations
{
    public static void Write(LintResult result, TextWriter writer, bool quiet)
    {
        foreach (var diagnostic in result.Diagnostics.OrderBy(d => d, DiagnosticOrder.ByLocation))
        {
            if (quiet && diagnostic.Severity != DiagnosticSeverity.Error) continue;
            writer.WriteLine(Format(result, diagnostic));
        }

        var infos = result.InfoCount == 0 ? "" : $", {result.InfoCount} info";
        var suppressed = result.SuppressedCount == 0
            ? ""
            : $", {result.SuppressedCount} suppressed";
        writer.WriteLine(
            $"BidiLint {ToolInfo.Version}: {result.Documents.Count} file(s), base {result.BaseCulture}, " +
            $"{result.KeyCount} entries — {result.ErrorCount} error(s), {result.WarningCount} warning(s)" +
            $"{infos}{suppressed} in {result.ElapsedMilliseconds} ms.");
    }

    public static string Format(LintResult result, Diagnostic diagnostic)
    {
        var command = diagnostic.Severity switch
        {
            DiagnosticSeverity.Error => "error",
            DiagnosticSeverity.Warning => "warning",
            _ => "notice",
        };

        var properties = new List<string>();
        var file = DisplayPath(result.WorkingDirectory, diagnostic.FilePath);
        if (file.Length > 0)
            properties.Add("file=" + EscapeProperty(file));

        if (diagnostic.Span is { } span)
        {
            properties.Add($"line={span.Start.Line}");
            properties.Add($"col={span.Start.Column}");
            properties.Add($"endLine={span.End.Line}");
            properties.Add($"endColumn={span.End.Column}");
        }

        properties.Add("title=" + EscapeProperty(diagnostic.Code));

        var message = diagnostic.Key is null
            ? diagnostic.Message
            : $"{diagnostic.Message} [{diagnostic.Key}]";
        return $"::{command} {string.Join(',', properties)}::{EscapeData(message)}";
    }

    public static string EscapeData(string value) =>
        value
            .Replace("%", "%25", StringComparison.Ordinal)
            .Replace("\r", "%0D", StringComparison.Ordinal)
            .Replace("\n", "%0A", StringComparison.Ordinal);

    public static string EscapeProperty(string value) =>
        EscapeData(value)
            .Replace(":", "%3A", StringComparison.Ordinal)
            .Replace(",", "%2C", StringComparison.Ordinal);

    private static string DisplayPath(string workingDirectory, string? path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        return Path.GetRelativePath(workingDirectory, path).Replace('\\', '/');
    }
}
