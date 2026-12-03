using System.Xml;
using System.Xml.Linq;

namespace BidiLint;

// XLIFF 1.2 and 2.0. One file usually holds the source language and one target
// language, so loading it produces both documents and they compare as a pair.
// .xlf and .xliff are accepted. A culture suffix on the file name
// (messages.ar.xlf) is the target language when the file does not say.
internal sealed class XliffAdapter : ILocaleAdapter, IMultiCultureAdapter
{
    public LocaleIdentity? Identify(
        string path,
        string workingDirectory,
        string baseCulture,
        IReadOnlySet<string>? layoutNames = null)
    {
        var extension = Path.GetExtension(path);
        if (!extension.Equals(".xlf", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".xliff", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new LocaleIdentity(
            path,
            Culture: "",
            ResourceSet(workingDirectory, path),
            LocaleFormat.Xliff);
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
        var loaded = XmlLocaleFile.Read(identity.FilePath, identity.Culture, diagnostics);
        if (loaded is null) return Array.Empty<LocaleDocument>();

        var (source, xml) = loaded.Value;
        var root = xml.Root;
        if (root is null || !root.Name.LocalName.Equals("xliff", StringComparison.OrdinalIgnoreCase))
        {
            diagnostics.Add(new Diagnostic(
                DiagnosticCodes.MalformedFile,
                DiagnosticSeverity.Error,
                "An XLIFF file must have an <xliff> root.",
                identity.FilePath,
                SpanOf(root, source)));
            return Array.Empty<LocaleDocument>();
        }

        var documents = new Dictionary<string, LocaleDocument>(StringComparer.OrdinalIgnoreCase);
        var fileNameCulture = CultureFromFileName(identity.FilePath);
        if (IsVersion2(root))
            ReadVersion2(root, identity, source, fileNameCulture, documents, diagnostics);
        else
            ReadVersion1(root, identity, source, fileNameCulture, documents, diagnostics);

        if (documents.Count == 0)
        {
            diagnostics.Add(new Diagnostic(
                DiagnosticCodes.CultureNotFound,
                DiagnosticSeverity.Error,
                "The XLIFF file has no source-language or target-language to lint.",
                identity.FilePath,
                SpanOf(root, source)));
        }

        return documents.Values.ToList();
    }

    private static void ReadVersion1(
        XElement root,
        LocaleIdentity identity,
        SourceText source,
        string? fileNameCulture,
        Dictionary<string, LocaleDocument> documents,
        List<Diagnostic> diagnostics)
    {
        var files = root.Elements().Where(element => element.Name.LocalName == "file").ToList();
        var prefixFile = files.Count > 1;
        foreach (var file in files)
        {
            var sourceLanguage = Language(file, "source-language");
            var targetLanguage = Language(file, "target-language") ?? fileNameCulture;
            var filePrefix = prefixFile ? file.Attribute("original")?.Value : null;
            var body = file.Elements().FirstOrDefault(element => element.Name.LocalName == "body") ?? file;
            WalkVersion1(body, filePrefix, sourceLanguage, targetLanguage, identity, source, documents, diagnostics);
        }
    }

    private static void WalkVersion1(
        XElement parent,
        string? prefix,
        string? sourceLanguage,
        string? targetLanguage,
        LocaleIdentity identity,
        SourceText source,
        Dictionary<string, LocaleDocument> documents,
        List<Diagnostic> diagnostics)
    {
        foreach (var child in parent.Elements())
        {
            if (child.Name.LocalName == "group")
            {
                var groupId = child.Attribute("id")?.Value;
                WalkVersion1(
                    child,
                    Join(prefix, groupId),
                    sourceLanguage,
                    targetLanguage,
                    identity,
                    source,
                    documents,
                    diagnostics);
                continue;
            }

            if (child.Name.LocalName != "trans-unit") continue;
            var id = child.Attribute("id")?.Value;
            if (string.IsNullOrEmpty(id)) continue;
            var key = Join(prefix, id) ?? id;
            AddPair(child, key, sourceLanguage, targetLanguage, identity, source, documents, diagnostics);
        }
    }

    private static void ReadVersion2(
        XElement root,
        LocaleIdentity identity,
        SourceText source,
        string? fileNameCulture,
        Dictionary<string, LocaleDocument> documents,
        List<Diagnostic> diagnostics)
    {
        var sourceLanguage = Language(root, "srcLang");
        var targetLanguage = Language(root, "trgLang") ?? fileNameCulture;
        var files = root.Elements().Where(element => element.Name.LocalName == "file").ToList();
        var prefixFile = files.Count > 1;
        foreach (var file in files)
        {
            var fileSource = Language(file, "srcLang") ?? sourceLanguage;
            var fileTarget = Language(file, "trgLang") ?? targetLanguage;
            var filePrefix = prefixFile ? file.Attribute("id")?.Value : null;
            WalkVersion2(file, filePrefix, fileSource, fileTarget, identity, source, documents, diagnostics);
        }
    }

    private static void WalkVersion2(
        XElement parent,
        string? prefix,
        string? sourceLanguage,
        string? targetLanguage,
        LocaleIdentity identity,
        SourceText source,
        Dictionary<string, LocaleDocument> documents,
        List<Diagnostic> diagnostics)
    {
        foreach (var child in parent.Elements())
        {
            if (child.Name.LocalName == "group")
            {
                WalkVersion2(
                    child,
                    Join(prefix, child.Attribute("id")?.Value),
                    sourceLanguage,
                    targetLanguage,
                    identity,
                    source,
                    documents,
                    diagnostics);
                continue;
            }

            if (child.Name.LocalName != "unit") continue;
            var id = child.Attribute("id")?.Value;
            if (string.IsNullOrEmpty(id)) continue;
            var segments = child.Descendants().Where(element => element.Name.LocalName == "segment").ToList();
            for (var index = 0; index < segments.Count; index++)
            {
                var key = segments.Count == 1 ? Join(prefix, id) ?? id : $"{Join(prefix, id) ?? id}#{index + 1}";
                AddPair(segments[index], key, sourceLanguage, targetLanguage, identity, source, documents, diagnostics);
            }
        }
    }

    private static void AddPair(
        XElement container,
        string key,
        string? sourceLanguage,
        string? targetLanguage,
        LocaleIdentity identity,
        SourceText source,
        Dictionary<string, LocaleDocument> documents,
        List<Diagnostic> diagnostics)
    {
        var sourceElement = container.Elements().FirstOrDefault(element => element.Name.LocalName == "source");
        var targetElement = container.Elements().FirstOrDefault(element => element.Name.LocalName == "target");
        if (sourceLanguage is not null && sourceElement is not null)
        {
            AddEntry(
                Document(documents, identity, source, sourceLanguage),
                key,
                Flatten(sourceElement),
                SpanOf(sourceElement, source),
                diagnostics);
        }

        if (targetLanguage is not null &&
            !string.Equals(targetLanguage, sourceLanguage, StringComparison.OrdinalIgnoreCase))
        {
            var targetDocument = Document(documents, identity, source, targetLanguage);
            if (targetElement is not null)
            {
                AddEntry(
                    targetDocument,
                    key,
                    Flatten(targetElement),
                    SpanOf(targetElement, source),
                    diagnostics);
            }
        }
    }

    private static LocaleDocument Document(
        Dictionary<string, LocaleDocument> documents,
        LocaleIdentity identity,
        SourceText source,
        string culture)
    {
        if (documents.TryGetValue(culture, out var document)) return document;
        document = new LocaleDocument
        {
            Culture = culture,
            FilePath = identity.FilePath,
            Format = LocaleFormat.Xliff,
            ResourceSet = identity.ResourceSet,
            Source = source,
        };
        documents.Add(culture, document);
        return document;
    }

    private static void AddEntry(
        LocaleDocument document,
        string key,
        string value,
        SourceSpan? span,
        List<Diagnostic> diagnostics)
    {
        if (document.Entries.ContainsKey(key))
        {
            diagnostics.Add(new Diagnostic(
                DiagnosticCodes.DuplicateKey,
                DiagnosticSeverity.Error,
                $"Key \"{key}\" appears more than once. The first value is used.",
                document.FilePath,
                span,
                document.Culture,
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
        };
    }

    private static string Flatten(XElement element)
    {
        var builder = new System.Text.StringBuilder();
        foreach (var node in element.Nodes())
        {
            switch (node)
            {
                case XText text:
                    builder.Append(text.Value);
                    break;
                case XElement child when child.Name.LocalName is "x" or "ph" or "bx" or "ex":
                    builder.Append('{');
                    builder.Append(child.Attribute("id")?.Value ?? child.Name.LocalName);
                    builder.Append('}');
                    break;
                case XElement child:
                    builder.Append(Flatten(child));
                    break;
            }
        }

        return builder.ToString();
    }

    private static bool IsVersion2(XElement root) =>
        root.Attribute("version")?.Value.StartsWith('2') == true ||
        root.Attribute("srcLang") is not null;

    private static string? Language(XElement element, string attribute)
    {
        var value = element.Attribute(attribute)?.Value;
        return CultureTag.TryParse(value, out var tag) ? tag!.Name : null;
    }

    private static string? CultureFromFileName(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        var parts = name.Split('.');
        if (parts.Length < 2) return null;
        return CultureTag.TryParse(parts[^1], out var tag) ? tag!.Name : null;
    }

    private static string? Join(string? prefix, string? id)
    {
        if (string.IsNullOrEmpty(id)) return prefix;
        if (string.IsNullOrEmpty(prefix)) return id;
        return prefix + "." + id;
    }

    private static string ResourceSet(string workingDirectory, string path)
    {
        var relative = Path.GetRelativePath(workingDirectory, path).Replace('\\', '/');
        var directory = Path.GetDirectoryName(relative)?.Replace('\\', '/') ?? "";
        var name = Path.GetFileNameWithoutExtension(relative);
        var parts = name.Split('.');
        if (parts.Length > 1 && CultureTag.TryParse(parts[^1], out _))
            name = string.Join('.', parts[..^1]);
        return string.IsNullOrEmpty(directory) || directory == "."
            ? name
            : directory + "/" + name;
    }

    private static SourceSpan? SpanOf(XElement? element, SourceText source)
    {
        if (element is not IXmlLineInfo info || !info.HasLineInfo()) return null;
        return SourceSpan.At(source.PositionAt(Math.Max(1, info.LineNumber), Math.Max(1, info.LinePosition)));
    }
}

internal interface IMultiCultureAdapter
{
    IReadOnlyList<LocaleDocument> LoadCultures(LocaleIdentity identity, List<Diagnostic> diagnostics);
}
