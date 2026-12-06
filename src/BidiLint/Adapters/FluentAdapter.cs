using System.Text;

namespace BidiLint;

// A Fluent (.ftl) subset: messages, terms, attributes, and select variants.
// Placeables { $name } are rewritten to {name} so placeholder comparison can
// see them. Comments that start at column 0 are ignored.
internal sealed class FluentAdapter : ILocaleAdapter
{
    public LocaleIdentity? Identify(
        string path,
        string workingDirectory,
        string baseCulture,
        IReadOnlySet<string>? layoutNames = null)
    {
        if (!Path.GetExtension(path).Equals(".ftl", StringComparison.OrdinalIgnoreCase))
            return null;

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
                    LocaleFormat.Fluent);
            }
        }

        var stem = Path.GetFileNameWithoutExtension(path);
        if (CultureTag.TryParse(stem, out var fileCulture))
        {
            var resourceSet = segments.Length <= 1
                ? "."
                : string.Join('/', segments, 0, segments.Length - 1);
            return new LocaleIdentity(path, fileCulture!.Name, resourceSet, LocaleFormat.Fluent);
        }

        var dot = stem.LastIndexOf('.');
        if (dot > 0 && CultureTag.TryParse(stem[(dot + 1)..], out var suffixCulture))
        {
            var name = stem[..dot] + ".ftl";
            var parent = segments.Length <= 1
                ? ""
                : string.Join('/', segments, 0, segments.Length - 1);
            var resourceSet = parent.Length == 0 ? name : $"{parent}/{name}";
            return new LocaleIdentity(path, suffixCulture!.Name, resourceSet, LocaleFormat.Fluent);
        }

        return null;
    }

    public LocaleDocument? Load(LocaleIdentity identity, List<Diagnostic> diagnostics)
    {
        var source = JsonLocaleFile.Read(identity.FilePath, identity.Culture, diagnostics);
        if (source is null) return null;
        return FluentParser.Parse(identity, source, diagnostics);
    }
}

internal static class FluentParser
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
            Format = LocaleFormat.Fluent,
            ResourceSet = identity.ResourceSet,
            Source = source,
        };

        var lines = source.Text.Split('\n');
        string? currentId = null;
        var body = new StringBuilder();
        var currentLine = 1;
        for (var index = 0; index < lines.Length; index++)
        {
            var raw = lines[index];
            if (raw.EndsWith('\r')) raw = raw[..^1];
            if (raw.Length == 0 || raw[0] == '#') continue;

            if (TryMessage(raw, out var id, out var rest))
            {
                Flush(document, diagnostics, identity, source, currentId, body, currentLine);
                currentId = id;
                currentLine = index + 1;
                body.Clear();
                if (rest.Length > 0) body.Append(rest);
                continue;
            }

            if (currentId is not null && TryAttribute(raw, out var attribute, out var attributeValue))
            {
                Add(document, $"{currentId}.{attribute}", attributeValue);
                continue;
            }

            if (currentId is not null && char.IsWhiteSpace(raw[0]))
            {
                if (body.Length > 0) body.Append('\n');
                body.Append(raw.Trim());
            }
        }

        Flush(document, diagnostics, identity, source, currentId, body, currentLine);
        return document;
    }

    private static void Flush(
        LocaleDocument document,
        List<Diagnostic> diagnostics,
        LocaleIdentity identity,
        SourceText source,
        string? id,
        StringBuilder body,
        int line)
    {
        if (id is null) return;
        var text = body.ToString().Trim();
        if (text.Contains("->", StringComparison.Ordinal))
        {
            if (!AddVariants(document, id, text))
            {
                var position = source.PositionAt(line, 1);
                diagnostics.Add(new Diagnostic(
                    DiagnosticCodes.MalformedFile,
                    DiagnosticSeverity.Error,
                    $"Fluent message \"{id}\" has a select expression with no variants.",
                    identity.FilePath,
                    new SourceSpan(position, position),
                    identity.Culture,
                    id));
                document.Entries.Clear();
            }

            return;
        }

        Add(document, id, RewritePlaceables(text));
    }

    private static bool AddVariants(LocaleDocument document, string id, string text)
    {
        var found = false;
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.Trim();
            if (!TryVariant(trimmed, out var name, out var value)) continue;
            found = true;
            Add(document, $"{id}[{name}]", RewritePlaceables(value));
        }

        return found;
    }

    private static bool TryVariant(string text, out string name, out string value)
    {
        name = "";
        value = "";
        var index = 0;
        if (index < text.Length && text[index] == '*') index++;
        if (index >= text.Length || text[index] != '[') return false;
        var end = text.IndexOf(']', index + 1);
        if (end < 0) return false;
        name = text[(index + 1)..end].Trim();
        if (name.Length == 0) return false;
        value = text[(end + 1)..].Trim();
        return true;
    }

    private static bool TryMessage(string text, out string id, out string rest)
    {
        id = "";
        rest = "";
        if (text.Length == 0 || char.IsWhiteSpace(text[0])) return false;
        var start = text[0] == '-' ? 1 : 0;
        if (start >= text.Length || !char.IsLetter(text[start])) return false;
        var index = start + 1;
        while (index < text.Length && (char.IsLetterOrDigit(text[index]) || text[index] is '_' or '-'))
            index++;
        var cursor = index;
        while (cursor < text.Length && char.IsWhiteSpace(text[cursor])) cursor++;
        if (cursor >= text.Length || text[cursor] != '=') return false;
        cursor++;
        if (cursor < text.Length && text[cursor] == ' ') cursor++;
        id = text[..index];
        rest = cursor < text.Length ? text[cursor..] : "";
        return true;
    }

    private static bool TryAttribute(string text, out string id, out string value)
    {
        id = "";
        value = "";
        var index = 0;
        while (index < text.Length && char.IsWhiteSpace(text[index])) index++;
        if (index >= text.Length || text[index] != '.') return false;
        index++;
        var start = index;
        if (start >= text.Length || !char.IsLetter(text[start])) return false;
        index++;
        while (index < text.Length && (char.IsLetterOrDigit(text[index]) || text[index] is '_' or '-'))
            index++;
        var cursor = index;
        while (cursor < text.Length && char.IsWhiteSpace(text[cursor])) cursor++;
        if (cursor >= text.Length || text[cursor] != '=') return false;
        cursor++;
        if (cursor < text.Length && text[cursor] == ' ') cursor++;
        id = text[start..index];
        value = RewritePlaceables(cursor < text.Length ? text[cursor..] : "");
        return true;
    }

    private static void Add(LocaleDocument document, string key, string value)
    {
        if (document.Entries.ContainsKey(key)) return;
        document.Entries.Add(key, new LocaleEntry
        {
            Key = key,
            Value = value,
            Document = document,
        });
    }

    private static string RewritePlaceables(string value)
    {
        var builder = new StringBuilder(value.Length);
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] != '{')
            {
                builder.Append(value[index]);
                continue;
            }

            var cursor = index + 1;
            while (cursor < value.Length && char.IsWhiteSpace(value[cursor])) cursor++;
            if (cursor >= value.Length || value[cursor] != '$')
            {
                builder.Append(value[index]);
                continue;
            }

            var nameStart = ++cursor;
            while (cursor < value.Length && (char.IsLetterOrDigit(value[cursor]) || value[cursor] is '_' or '-'))
                cursor++;
            var nameEnd = cursor;
            while (cursor < value.Length && value[cursor] != '}') cursor++;
            if (cursor >= value.Length || nameEnd == nameStart)
            {
                builder.Append(value[index]);
                continue;
            }

            builder.Append('{');
            builder.Append(value.AsSpan(nameStart, nameEnd - nameStart));
            builder.Append('}');
            index = cursor;
        }

        return builder.ToString();
    }
}
