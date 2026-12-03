using System.Net;
using System.Text;

namespace BidiLint;

// JUnit XML so a CI system that only understands test reports can show findings.
// Errors and warnings are failures. Infos are skipped. A clean run is one
// passing testcase, so an empty suite is not mistaken for a broken report.
internal static class JUnitReporter
{
    public static void Write(LintResult result, TextWriter writer, bool quiet)
    {
        var diagnostics = result.Diagnostics
            .Where(diagnostic => !quiet || diagnostic.Severity == DiagnosticSeverity.Error)
            .OrderBy(diagnostic => diagnostic, DiagnosticOrder.ByLocation)
            .ToList();
        var failures = diagnostics.Count(diagnostic => diagnostic.Severity != DiagnosticSeverity.Info);
        var skipped = diagnostics.Count - failures;
        var tests = Math.Max(diagnostics.Count, 1);

        var builder = new StringBuilder();
        builder.AppendLine("""<?xml version="1.0" encoding="utf-8"?>""");
        builder.Append("<testsuites><testsuite name=\"BidiLint\" tests=\"");
        builder.Append(tests);
        builder.Append("\" failures=\"");
        builder.Append(failures);
        builder.Append("\" errors=\"0\" skipped=\"");
        builder.Append(skipped);
        builder.AppendLine("\">");

        if (diagnostics.Count == 0)
        {
            builder.AppendLine("<testcase classname=\"BidiLint\" name=\"lint\"/>");
        }

        foreach (var diagnostic in diagnostics)
        {
            var path = DisplayPath(result.WorkingDirectory, diagnostic.FilePath);
            var name = diagnostic.Key ?? diagnostic.Code;
            builder.Append("<testcase classname=\"");
            builder.Append(Escape(path.Length == 0 ? "BidiLint" : path));
            builder.Append("\" name=\"");
            builder.Append(Escape(name));
            builder.AppendLine("\">");
            var body = FormatBody(path, diagnostic);
            if (diagnostic.Severity == DiagnosticSeverity.Info)
            {
                builder.Append("<skipped message=\"");
                builder.Append(Escape(diagnostic.Message));
                builder.AppendLine("\"/>");
            }
            else
            {
                builder.Append("<failure type=\"");
                builder.Append(Escape(diagnostic.Code));
                builder.Append("\" message=\"");
                builder.Append(Escape(diagnostic.Message));
                builder.Append("\">");
                builder.Append(Escape(body));
                builder.AppendLine("</failure>");
            }

            builder.AppendLine("</testcase>");
        }

        builder.AppendLine("</testsuite></testsuites>");
        writer.Write(builder.ToString());
    }

    private static string FormatBody(string path, Diagnostic diagnostic)
    {
        var location = diagnostic.Span is { } span
            ? $"{path}:{span.Start.Line}:{span.Start.Column}"
            : path;
        var key = diagnostic.Key is null ? "" : $" [{diagnostic.Key}]";
        return $"{location} {diagnostic.Code}{key}: {diagnostic.Message}";
    }

    private static string Escape(string value) => WebUtility.HtmlEncode(value);

    private static string DisplayPath(string workingDirectory, string? path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        return Path.GetRelativePath(workingDirectory, path).Replace('\\', '/');
    }
}
