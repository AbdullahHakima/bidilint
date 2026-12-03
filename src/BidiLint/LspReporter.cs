using System.Text.Json;
using System.Text.Json.Serialization;

namespace BidiLint;

// One JSON-RPC notification per locale file. An editor extension can publish
// these without speaking the rest of the language server protocol. Lines and
// characters are zero-based, and the end position is exclusive.
internal static class LspReporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static void Write(LintResult result, TextWriter writer, bool quiet)
    {
        foreach (var group in Groups(result, quiet))
        {
            var notification = new LspNotification(
                "2.0",
                "textDocument/publishDiagnostics",
                new LspParams(
                    ToUri(group.Path),
                    group.Diagnostics.Select(ToDiagnostic).ToList()));
            writer.WriteLine(JsonSerializer.Serialize(notification, JsonOptions));
        }
    }

    private static List<LspGroup> Groups(LintResult result, bool quiet)
    {
        var groups = new Dictionary<string, List<Diagnostic>>(StringComparer.Ordinal);
        foreach (var document in result.Documents)
            groups.TryAdd(document.FilePath, new List<Diagnostic>());

        foreach (var diagnostic in result.Diagnostics.OrderBy(item => item, DiagnosticOrder.ByLocation))
        {
            if (diagnostic.FilePath is null) continue;
            if (quiet && diagnostic.Severity != DiagnosticSeverity.Error) continue;
            if (!groups.TryGetValue(diagnostic.FilePath, out var list))
            {
                list = new List<Diagnostic>();
                groups.Add(diagnostic.FilePath, list);
            }

            list.Add(diagnostic);
        }

        return groups
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new LspGroup(pair.Key, pair.Value))
            .ToList();
    }

    private static LspDiagnostic ToDiagnostic(Diagnostic diagnostic) =>
        new(
            ToRange(diagnostic.Span),
            Severity(diagnostic.Severity),
            diagnostic.Code,
            "bidilint",
            diagnostic.Message);

    private static LspRange ToRange(SourceSpan? span)
    {
        if (span is null)
            return new LspRange(new LspPosition(0, 0), new LspPosition(0, 0));

        return new LspRange(
            new LspPosition(Math.Max(0, span.Value.Start.Line - 1), Math.Max(0, span.Value.Start.Column - 1)),
            new LspPosition(Math.Max(0, span.Value.End.Line - 1), Math.Max(0, span.Value.End.Column - 1)));
    }

    private static int Severity(DiagnosticSeverity severity) => severity switch
    {
        DiagnosticSeverity.Error => 1,
        DiagnosticSeverity.Warning => 2,
        _ => 3,
    };

    private static string ToUri(string path)
    {
        var full = Path.GetFullPath(path);
        return new Uri(full).AbsoluteUri;
    }

    private sealed record LspGroup(string Path, List<Diagnostic> Diagnostics);

    private sealed record LspNotification(
        [property: JsonPropertyName("jsonrpc")] string Jsonrpc,
        [property: JsonPropertyName("method")] string Method,
        [property: JsonPropertyName("params")] LspParams Params);

    private sealed record LspParams(
        [property: JsonPropertyName("uri")] string Uri,
        [property: JsonPropertyName("diagnostics")] List<LspDiagnostic> Diagnostics);

    private sealed record LspDiagnostic(
        [property: JsonPropertyName("range")] LspRange Range,
        [property: JsonPropertyName("severity")] int Severity,
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("source")] string Source,
        [property: JsonPropertyName("message")] string Message);

    private sealed record LspRange(
        [property: JsonPropertyName("start")] LspPosition Start,
        [property: JsonPropertyName("end")] LspPosition End);

    private sealed record LspPosition(
        [property: JsonPropertyName("line")] int Line,
        [property: JsonPropertyName("character")] int Character);
}
