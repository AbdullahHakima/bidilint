using System.Text.Json;

namespace BidiLint;

// Apple String Catalogs (.xcstrings). One file holds every localization of a
// string key. stringUnit values are plain entries. plural variations become
// key[one], key[other], and the existing plural-group comparison applies.
internal sealed class XcstringsAdapter : ILocaleAdapter, IMultiCultureAdapter
{
    public LocaleIdentity? Identify(
        string path,
        string workingDirectory,
        string baseCulture,
        IReadOnlySet<string>? layoutNames = null)
    {
        if (!Path.GetExtension(path).Equals(".xcstrings", StringComparison.OrdinalIgnoreCase))
            return null;

        var relative = Path.GetRelativePath(workingDirectory, path).Replace('\\', '/');
        var directory = Path.GetDirectoryName(relative)?.Replace('\\', '/') ?? "";
        var name = Path.GetFileNameWithoutExtension(relative);
        var resourceSet = string.IsNullOrEmpty(directory) || directory == "."
            ? name
            : directory + "/" + name;
        return new LocaleIdentity(path, "", resourceSet, LocaleFormat.Xcstrings);
    }

    public LocaleDocument? Load(LocaleIdentity identity, List<Diagnostic> diagnostics)
    {
        var documents = LoadCultures(identity, diagnostics);
        if (documents.Count == 0) return null;
        if (!string.IsNullOrEmpty(identity.Culture))
        {
            foreach (var document in documents)
            {
                if (string.Equals(document.Culture, identity.Culture, StringComparison.OrdinalIgnoreCase))
                    return document;
            }

            return null;
        }

        return documents[0];
    }

    public IReadOnlyList<LocaleDocument> LoadCultures(
        LocaleIdentity identity,
        List<Diagnostic> diagnostics)
    {
        var source = JsonLocaleFile.Read(identity.FilePath, identity.Culture, diagnostics);
        if (source is null) return Array.Empty<LocaleDocument>();

        try
        {
            var reader = new XcstringsReader(identity, source, diagnostics);
            return reader.Read();
        }
        catch (JsonException ex)
        {
            var position = source.PositionAtLineByteOffset(
                (int)(ex.LineNumber ?? 0),
                (int)(ex.BytePositionInLine ?? 0));
            diagnostics.Add(new Diagnostic(
                DiagnosticCodes.MalformedFile,
                DiagnosticSeverity.Error,
                ex.Message,
                identity.FilePath,
                SourceSpan.At(position)));
            return Array.Empty<LocaleDocument>();
        }
    }
}

internal sealed class XcstringsReader
{
    private readonly LocaleIdentity _identity;
    private readonly SourceText _source;
    private readonly List<Diagnostic> _diagnostics;
    private readonly Dictionary<string, LocaleDocument> _documents = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _path = new();

    public XcstringsReader(LocaleIdentity identity, SourceText source, List<Diagnostic> diagnostics)
    {
        _identity = identity;
        _source = source;
        _diagnostics = diagnostics;
    }

    public IReadOnlyList<LocaleDocument> Read()
    {
        var reader = new Utf8JsonReader(
            _source.Bytes,
            new JsonReaderOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            AddMalformed("A string catalog must be a JSON object.", Span(reader));
            return Array.Empty<LocaleDocument>();
        }

        ReadObject(ref reader);
        return _documents.Values.ToList();
    }

    private void ReadObject(ref Utf8JsonReader reader)
    {
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
                throw new JsonException($"Expected a property name but found {reader.TokenType}.");

            var name = reader.GetString() ?? "";
            if (!reader.Read())
                throw new JsonException("Unexpected end of JSON after a property name.");

            _path.Add(name);
            ReadValue(ref reader);
            _path.RemoveAt(_path.Count - 1);
        }
    }

    private void ReadValue(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.StartObject:
                ReadObject(ref reader);
                break;
            case JsonTokenType.StartArray:
                SkipArray(ref reader);
                break;
            case JsonTokenType.String when IsStringUnitValue():
                AddString(reader.GetString() ?? "", Span(reader));
                break;
            default:
                break;
        }
    }

    private static void SkipArray(ref Utf8JsonReader reader)
    {
        var depth = 0;
        do
        {
            if (reader.TokenType == JsonTokenType.StartArray) depth++;
            else if (reader.TokenType == JsonTokenType.EndArray) depth--;
        }
        while (depth > 0 && reader.Read());
    }

    // strings.<key>.localizations.<culture>.stringUnit.value
    // strings.<key>.localizations.<culture>.variations.plural.<form>.stringUnit.value
    private bool IsStringUnitValue()
    {
        if (_path.Count < 6) return false;
        if (!string.Equals(_path[0], "strings", StringComparison.Ordinal)) return false;
        if (!string.Equals(_path[2], "localizations", StringComparison.Ordinal)) return false;
        if (!string.Equals(_path[^2], "stringUnit", StringComparison.Ordinal)) return false;
        return string.Equals(_path[^1], "value", StringComparison.Ordinal);
    }

    private void AddString(string value, SourceSpan span)
    {
        var culture = CultureTag.TryParse(_path[3], out var tag) ? tag!.Name : null;
        if (culture is null) return;

        var key = _path[1];
        PluralFormInfo? plural = null;
        var pluralIndex = _path.IndexOf("plural");
        if (pluralIndex > 0 && pluralIndex + 1 < _path.Count)
        {
            var form = _path[pluralIndex + 1];
            key = $"{_path[1]}[{form}]";
            plural = new PluralFormInfo(_path[1], form, PluralFormKind.Category);
        }

        var document = Document(culture);
        if (document.Entries.ContainsKey(key))
        {
            _diagnostics.Add(new Diagnostic(
                DiagnosticCodes.DuplicateKey,
                DiagnosticSeverity.Error,
                $"Key \"{key}\" appears more than once. The first value is used.",
                _identity.FilePath,
                span,
                culture,
                key));
            return;
        }

        document.Entries[key] = new LocaleEntry
        {
            Key = key,
            Value = value,
            Document = document,
            Span = span,
            KeySpan = span,
            Plural = plural,
        };
    }

    private LocaleDocument Document(string culture)
    {
        if (_documents.TryGetValue(culture, out var document)) return document;
        document = new LocaleDocument
        {
            Culture = culture,
            FilePath = _identity.FilePath,
            Format = LocaleFormat.Xcstrings,
            ResourceSet = _identity.ResourceSet,
            Source = _source,
        };
        _documents.Add(culture, document);
        return document;
    }

    private void AddMalformed(string message, SourceSpan span)
    {
        _diagnostics.Add(new Diagnostic(
            DiagnosticCodes.MalformedFile,
            DiagnosticSeverity.Error,
            message,
            _identity.FilePath,
            span));
    }

    private SourceSpan Span(Utf8JsonReader reader)
    {
        var start = _source.PositionAtByteOffset((int)reader.TokenStartIndex);
        var end = _source.PositionAtByteOffset((int)reader.BytesConsumed);
        return new SourceSpan(start, end);
    }
}
