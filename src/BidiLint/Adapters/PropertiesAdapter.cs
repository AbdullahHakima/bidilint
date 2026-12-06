using System.Globalization;
using System.Text;

namespace BidiLint;

// Java ResourceBundle .properties files. messages.properties is the base
// culture. messages_ar.properties and messages_ar_EG.properties are suffixed
// bundles. Values are UTF-8, and \u escapes are decoded.
internal sealed class PropertiesAdapter : ILocaleAdapter
{
    public LocaleIdentity? Identify(
        string path,
        string workingDirectory,
        string baseCulture,
        IReadOnlySet<string>? layoutNames = null)
    {
        if (!Path.GetExtension(path).Equals(".properties", StringComparison.OrdinalIgnoreCase))
            return null;

        var stem = Path.GetFileNameWithoutExtension(path);
        if (!TrySplitBundle(stem, baseCulture, out var basename, out var culture))
            return null;

        var segments = LocalePath.Segments(workingDirectory, path);
        var parent = segments.Length <= 1
            ? ""
            : string.Join('/', segments.Take(segments.Length - 1));
        var resourceSet = parent.Length == 0 ? basename : $"{parent}/{basename}";
        return new LocaleIdentity(path, culture, resourceSet, LocaleFormat.Properties);
    }

    public LocaleDocument? Load(LocaleIdentity identity, List<Diagnostic> diagnostics)
    {
        var source = JsonLocaleFile.Read(identity.FilePath, identity.Culture, diagnostics);
        if (source is null) return null;
        return PropertiesParser.Parse(identity, source, diagnostics);
    }

    internal static bool TrySplitBundle(
        string stem,
        string baseCulture,
        out string basename,
        out string culture)
    {
        var parts = stem.Split('_');
        var take = Math.Min(3, parts.Length - 1);
        while (take >= 1)
        {
            var suffix = string.Join('_', parts[^take..]);
            if (CultureTag.TryParse(suffix, out var tag) &&
                string.Join('_', parts[..^take]) is { Length: > 0 } name)
            {
                basename = name;
                culture = tag!.Name;
                return true;
            }

            take--;
        }

        if (!stem.Contains('_') && CultureTag.TryParse(baseCulture, out var baseTag))
        {
            basename = stem;
            culture = baseTag!.Name;
            return true;
        }

        basename = "";
        culture = "";
        return false;
    }
}

internal static class PropertiesParser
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
            Format = LocaleFormat.Properties,
            ResourceSet = identity.ResourceSet,
            Source = source,
        };

        var lines = source.Text.Split('\n');
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index < lines.Length; index++)
        {
            var logical = new StringBuilder();
            var startLine = index;
            var continued = false;
            while (true)
            {
                var raw = index < lines.Length ? lines[index] : "";
                if (raw.EndsWith('\r')) raw = raw[..^1];
                if (continued)
                    raw = raw.TrimStart();
                if (EndsWithContinuation(raw))
                {
                    logical.Append(raw[..^1]);
                    continued = true;
                    index++;
                    if (index >= lines.Length) break;
                    continue;
                }

                logical.Append(raw);
                break;
            }

            var text = logical.ToString();
            if (IsIgnorable(text)) continue;
            if (!TrySplitEntry(text, out var rawKey, out var rawValue, out var error))
            {
                Malformed(diagnostics, identity, source, startLine + 1, error);
                document.Entries.Clear();
                return document;
            }

            if (!TryUnescape(rawKey, out var key) || !TryUnescape(rawValue, out var value))
            {
                Malformed(diagnostics, identity, source, startLine + 1, "A \\u escape is not four hexadecimal digits.");
                document.Entries.Clear();
                return document;
            }

            var span = source.PositionAt(startLine + 1, 1);
            if (seen.TryGetValue(key, out var firstLine))
            {
                diagnostics.Add(new Diagnostic(
                    DiagnosticCodes.DuplicateKey,
                    DiagnosticSeverity.Error,
                    $"Key \"{key}\" appears more than once. The first value is used.",
                    identity.FilePath,
                    new SourceSpan(span, span),
                    identity.Culture,
                    key,
                    new[]
                    {
                        new RelatedDiagnostic(
                            "First occurrence.",
                            identity.FilePath,
                            new SourceSpan(source.PositionAt(firstLine, 1), source.PositionAt(firstLine, 1)),
                            key),
                    }));
                continue;
            }

            seen.Add(key, startLine + 1);
            document.Entries.Add(key, new LocaleEntry
            {
                Key = key,
                Value = value,
                Document = document,
                Span = new SourceSpan(span, span),
                KeySpan = new SourceSpan(span, span),
            });
        }

        return document;
    }

    private static bool IsIgnorable(string text)
    {
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch)) continue;
            return ch is '#' or '!';
        }

        return true;
    }

    private static bool EndsWithContinuation(string line)
    {
        var slashes = 0;
        for (var i = line.Length - 1; i >= 0 && line[i] == '\\'; i--)
            slashes++;
        return slashes % 2 == 1;
    }

    private static bool TrySplitEntry(
        string text,
        out string key,
        out string value,
        out string error)
    {
        var index = 0;
        while (index < text.Length && char.IsWhiteSpace(text[index]))
            index++;

        var keyBuilder = new StringBuilder();
        var separated = false;
        while (index < text.Length)
        {
            var current = text[index];
            if (current == '\\' && index + 1 < text.Length)
            {
                keyBuilder.Append(current);
                keyBuilder.Append(text[index + 1]);
                index += 2;
                continue;
            }

            if (current is '=' or ':' || char.IsWhiteSpace(current))
            {
                separated = true;
                index++;
                if (char.IsWhiteSpace(text[index - 1]))
                {
                    while (index < text.Length && char.IsWhiteSpace(text[index]))
                        index++;
                    if (index < text.Length && text[index] is '=' or ':')
                        index++;
                    while (index < text.Length && char.IsWhiteSpace(text[index]))
                        index++;
                }
                else
                {
                    while (index < text.Length && char.IsWhiteSpace(text[index]))
                        index++;
                }

                break;
            }

            keyBuilder.Append(current);
            index++;
        }

        key = keyBuilder.ToString();
        value = index < text.Length ? text[index..] : "";
        if (key.Length == 0)
        {
            error = "A properties entry needs a key.";
            return false;
        }

        if (!separated && value.Length == 0)
        {
            error = "";
            return true;
        }

        error = "";
        return true;
    }

    private static bool TryUnescape(string text, out string value)
    {
        var builder = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '\\')
            {
                builder.Append(text[i]);
                continue;
            }

            if (i + 1 >= text.Length)
            {
                value = "";
                return false;
            }

            var escaped = text[++i];
            switch (escaped)
            {
                case 'n': builder.Append('\n'); break;
                case 'r': builder.Append('\r'); break;
                case 't': builder.Append('\t'); break;
                case 'u':
                    if (i + 4 >= text.Length ||
                        !int.TryParse(
                            text.AsSpan(i + 1, 4),
                            NumberStyles.HexNumber,
                            CultureInfo.InvariantCulture,
                            out var code))
                    {
                        value = "";
                        return false;
                    }

                    builder.Append((char)code);
                    i += 4;
                    break;
                default:
                    builder.Append(escaped);
                    break;
            }
        }

        value = builder.ToString();
        return true;
    }

    private static void Malformed(
        List<Diagnostic> diagnostics,
        LocaleIdentity identity,
        SourceText source,
        int line,
        string message)
    {
        var position = source.PositionAt(line, 1);
        diagnostics.Add(new Diagnostic(
            DiagnosticCodes.MalformedFile,
            DiagnosticSeverity.Error,
            message,
            identity.FilePath,
            new SourceSpan(position, position),
            identity.Culture));
    }
}
