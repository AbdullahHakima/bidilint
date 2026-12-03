namespace BidiLint;

// A small YAML subset for locale maps: nested keys, plain scalars, and
// single- or double-quoted strings. Comments and blank lines are ignored.
// Multiline scalars, flow collections, anchors, and tabs are rejected instead
// of being guessed.
internal sealed class YamlAdapter : ILocaleAdapter
{
    public LocaleIdentity? Identify(
        string path,
        string workingDirectory,
        string baseCulture,
        IReadOnlySet<string>? layoutNames = null)
    {
        var extension = Path.GetExtension(path);
        if (!extension.Equals(".yml", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".yaml", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var segments = LocalePath.Segments(workingDirectory, path);
        if (segments.Length >= 3)
        {
            for (var i = segments.Length - 2; i >= 1; i--)
            {
                if (!CultureTag.TryParse(segments[i], out var directoryCulture)) continue;
                if (!LocalePath.IsLayoutName(segments[i - 1], layoutNames)) continue;
                return new LocaleIdentity(
                    path,
                    directoryCulture!.Name,
                    LocalePath.ResourceSet(segments, i),
                    LocaleFormat.Yaml);
            }
        }

        var stem = Path.GetFileNameWithoutExtension(path);
        if (!CultureTag.TryParse(stem, out var fileCulture)) return null;
        var resourceSet = segments.Length <= 1
            ? "."
            : string.Join('/', segments.Take(segments.Length - 1));
        return new LocaleIdentity(path, fileCulture!.Name, resourceSet, LocaleFormat.Yaml);
    }

    public LocaleDocument? Load(LocaleIdentity identity, List<Diagnostic> diagnostics)
    {
        var source = JsonLocaleFile.Read(identity.FilePath, identity.Culture, diagnostics);
        if (source is null) return null;
        return YamlLocaleParser.Parse(identity, source, diagnostics);
    }
}

internal static class YamlLocaleParser
{
    public static LocaleDocument Parse(
        LocaleIdentity identity,
        SourceText source,
        List<Diagnostic> diagnostics)
    {
        var document = new LocaleDocument
        {
            Culture = identity.Culture,
            FilePath = identity.FilePath,
            Format = LocaleFormat.Yaml,
            ResourceSet = identity.ResourceSet,
            Source = source,
        };

        var stack = new List<(int Indent, string Key)>();
        var lines = source.Text.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var raw = lines[index];
            if (raw.EndsWith('\r')) raw = raw[..^1];
            if (raw.Contains('\t'))
            {
                Malformed(diagnostics, identity, source, index + 1, "YAML locale files cannot use tabs.");
                document.Entries.Clear();
                return document;
            }

            var content = StripComment(raw);
            if (string.IsNullOrWhiteSpace(content)) continue;

            var indent = 0;
            while (indent < content.Length && content[indent] == ' ') indent++;
            var body = content[indent..];
            if (body.StartsWith('-') || body.StartsWith('[') || body.StartsWith('{') ||
                body.StartsWith('&') || body.StartsWith('*') || body.StartsWith('!'))
            {
                Malformed(
                    diagnostics,
                    identity,
                    source,
                    index + 1,
                    "Only nested string maps are supported. Lists, flow collections, anchors, and tags are not.");
                document.Entries.Clear();
                return document;
            }

            var colon = body.IndexOf(':');
            if (colon <= 0)
            {
                Malformed(diagnostics, identity, source, index + 1, "Expected a key followed by ':'.");
                document.Entries.Clear();
                return document;
            }

            var key = body[..colon].Trim();
            var valueText = body[(colon + 1)..].Trim();
            if (key.Length == 0 || key.Contains(' '))
            {
                Malformed(diagnostics, identity, source, index + 1, "YAML keys must be a single token.");
                document.Entries.Clear();
                return document;
            }

            while (stack.Count > 0 && indent <= stack[^1].Indent)
                stack.RemoveAt(stack.Count - 1);

            var fullKey = stack.Count == 0 ? key : stack[^1].Key + "." + key;
            if (valueText.Length == 0)
            {
                stack.Add((indent, fullKey));
                continue;
            }

            if (valueText is "|" or ">" or "|-" or "|+" or ">-" or ">+")
            {
                Malformed(diagnostics, identity, source, index + 1, "Multiline YAML scalars are not supported.");
                document.Entries.Clear();
                return document;
            }

            if (!TryDecode(valueText, out var value))
            {
                Malformed(diagnostics, identity, source, index + 1, "The YAML string is not closed or uses an unsupported escape.");
                document.Entries.Clear();
                return document;
            }

            var span = SourceSpan.At(source.PositionAt(index + 1, indent + colon + 2));
            if (document.Entries.ContainsKey(fullKey))
            {
                diagnostics.Add(new Diagnostic(
                    DiagnosticCodes.DuplicateKey,
                    DiagnosticSeverity.Error,
                    $"Key \"{fullKey}\" appears more than once. The first value is used.",
                    identity.FilePath,
                    span,
                    identity.Culture,
                    fullKey));
                continue;
            }

            document.Entries[fullKey] = new LocaleEntry
            {
                Key = fullKey,
                Value = value,
                Document = document,
                Span = span,
                KeySpan = span,
            };
        }

        return document;
    }

    private static string StripComment(string line)
    {
        var quote = '\0';
        for (var i = 0; i < line.Length; i++)
        {
            var current = line[i];
            if (quote != '\0')
            {
                if (current == quote) quote = '\0';
                continue;
            }

            if (current is '"' or '\'')
            {
                quote = current;
                continue;
            }

            if (current == '#') return line[..i];
        }

        return line;
    }

    private static bool TryDecode(string text, out string value)
    {
        value = text;
        if (text.Length >= 2 && text[0] == '"' && text[^1] == '"')
        {
            var builder = new System.Text.StringBuilder();
            for (var i = 1; i < text.Length - 1; i++)
            {
                if (text[i] != '\\')
                {
                    builder.Append(text[i]);
                    continue;
                }

                if (i + 1 >= text.Length - 1) return false;
                i++;
                builder.Append(text[i] switch
                {
                    'n' => '\n',
                    't' => '\t',
                    '\\' => '\\',
                    '"' => '"',
                    _ => '\0',
                });
                if (builder[^1] == '\0' && text[i] != '0') return false;
            }

            value = builder.ToString();
            return true;
        }

        if (text.Length >= 2 && text[0] == '\'' && text[^1] == '\'')
        {
            value = text[1..^1].Replace("''", "'", StringComparison.Ordinal);
            return true;
        }

        if (text.StartsWith('"') || text.StartsWith('\'')) return false;
        value = text;
        return true;
    }

    private static void Malformed(
        List<Diagnostic> diagnostics,
        LocaleIdentity identity,
        SourceText source,
        int line,
        string message)
    {
        diagnostics.Add(new Diagnostic(
            DiagnosticCodes.MalformedFile,
            DiagnosticSeverity.Error,
            message,
            identity.FilePath,
            SourceSpan.At(source.PositionAt(line, 1)),
            identity.Culture));
    }
}
