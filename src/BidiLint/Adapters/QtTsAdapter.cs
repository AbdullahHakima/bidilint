using System.Xml.Linq;

namespace BidiLint;

// Qt Linguist .ts files. One file holds the source language and the
// translation. TypeScript sources share the extension and are ignored unless
// the file is a <TS> document.
internal sealed class QtTsAdapter : ILocaleAdapter, IMultiCultureAdapter
{
    public LocaleIdentity? Identify(
        string path,
        string workingDirectory,
        string baseCulture,
        IReadOnlySet<string>? layoutNames = null)
    {
        if (!Path.GetExtension(path).Equals(".ts", StringComparison.OrdinalIgnoreCase))
            return null;
        if (!LooksLikeQt(path)) return null;

        var segments = LocalePath.Segments(workingDirectory, path);
        var stem = Path.GetFileNameWithoutExtension(path);
        var basename = stem;
        if (PropertiesAdapter.TrySplitBundle(stem, baseCulture, out var bundleName, out _))
            basename = bundleName;

        var parent = segments.Length <= 1
            ? ""
            : string.Join('/', segments, 0, segments.Length - 1);
        var resourceSet = parent.Length == 0 ? basename : $"{parent}/{basename}";
        return new LocaleIdentity(path, baseCulture, resourceSet, LocaleFormat.QtTs);
    }

    public LocaleDocument? Load(LocaleIdentity identity, List<Diagnostic> diagnostics)
    {
        var cultures = LoadCultures(identity, diagnostics);
        return cultures.Count == 0 ? null : cultures[0];
    }

    public IReadOnlyList<LocaleDocument> LoadCultures(
        LocaleIdentity identity,
        List<Diagnostic> diagnostics)
    {
        var read = XmlLocaleFile.Read(identity.FilePath, identity.Culture, diagnostics);
        if (read is null) return Array.Empty<LocaleDocument>();
        var (source, document) = read.Value;
        if (document.Root is null || document.Root.Name.LocalName != "TS")
        {
            diagnostics.Add(new Diagnostic(
                DiagnosticCodes.MalformedFile,
                DiagnosticSeverity.Error,
                "A Qt .ts file must have a TS root element.",
                identity.FilePath,
                Culture: identity.Culture));
            return Array.Empty<LocaleDocument>();
        }

        var sourceCulture = CultureOf(document.Root.Attribute("sourcelanguage")?.Value, identity.Culture);
        var targetCulture = CultureOf(document.Root.Attribute("language")?.Value, "");
        if (sourceCulture is null)
        {
            diagnostics.Add(new Diagnostic(
                DiagnosticCodes.CultureNotFound,
                DiagnosticSeverity.Error,
                "Cannot read a culture from sourcelanguage or the file name.",
                identity.FilePath));
            return Array.Empty<LocaleDocument>();
        }

        var documents = new List<LocaleDocument>();
        var sourceDocument = NewDocument(identity, source, sourceCulture);
        documents.Add(sourceDocument);
        LocaleDocument? targetDocument = null;
        if (targetCulture is not null &&
            !string.Equals(targetCulture, sourceCulture, StringComparison.OrdinalIgnoreCase))
        {
            targetDocument = NewDocument(identity, source, targetCulture);
            documents.Add(targetDocument);
        }

        foreach (var context in document.Root.Elements().Where(element => element.Name.LocalName == "context"))
        {
            var contextName = context.Elements().FirstOrDefault(element => element.Name.LocalName == "name")?.Value
                ?? "";
            foreach (var message in context.Elements().Where(element => element.Name.LocalName == "message"))
            {
                var translation = message.Elements().FirstOrDefault(element => element.Name.LocalName == "translation");
                var type = translation?.Attribute("type")?.Value;
                if (type is "obsolete" or "vanished") continue;

                var sourceText = message.Elements().FirstOrDefault(element => element.Name.LocalName == "source")?.Value
                    ?? "";
                var id = message.Attribute("id")?.Value;
                var key = string.IsNullOrEmpty(id)
                    ? Join(contextName, sourceText)
                    : Join(contextName, id);
                var forms = translation?.Elements().Where(element => element.Name.LocalName == "numerusform").ToList()
                    ?? new List<XElement>();
                if (forms.Count == 0)
                {
                    Add(sourceDocument, key, sourceText, message, null);
                    if (targetDocument is not null)
                        Add(targetDocument, key, translation?.Value ?? "", translation, null);
                    continue;
                }

                for (var index = 0; index < forms.Count; index++)
                {
                    var formKey = $"{key}[{index}]";
                    var plural = new PluralFormInfo(key, index.ToString(System.Globalization.CultureInfo.InvariantCulture), PluralFormKind.Numeric);
                    Add(sourceDocument, formKey, sourceText, message, plural);
                    if (targetDocument is not null)
                        Add(targetDocument, formKey, forms[index].Value ?? "", forms[index], plural);
                }
            }
        }

        return documents;
    }

    private static void Add(
        LocaleDocument document,
        string key,
        string value,
        XElement? element,
        PluralFormInfo? plural)
    {
        if (document.Entries.ContainsKey(key)) return;
        var span = SpanOf(element);
        document.Entries.Add(key, new LocaleEntry
        {
            Key = key,
            Value = value ?? "",
            Document = document,
            Span = span,
            KeySpan = span,
            Plural = plural,
        });
    }

    private static LocaleDocument NewDocument(LocaleIdentity identity, SourceText source, string culture) =>
        new()
        {
            Culture = culture,
            FilePath = identity.FilePath,
            Format = LocaleFormat.QtTs,
            ResourceSet = identity.ResourceSet,
            Source = source,
        };

    private static string? CultureOf(string? value, string fallback)
    {
        if (CultureTag.TryParse(value, out var tag)) return tag!.Name;
        if (CultureTag.TryParse(fallback, out var fallbackTag)) return fallbackTag!.Name;
        return null;
    }

    private static string Join(string context, string name) =>
        context.Length == 0 ? name : $"{context}/{name}";

    private static SourceSpan? SpanOf(XElement? element)
    {
        if (element is not System.Xml.IXmlLineInfo info || !info.HasLineInfo() || info.LineNumber <= 0)
            return null;
        var position = new SourcePosition(info.LineNumber, Math.Max(1, info.LinePosition), 0);
        return new SourceSpan(position, position);
    }

    private static bool LooksLikeQt(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var buffer = new byte[512];
            var read = stream.Read(buffer, 0, buffer.Length);
            var text = System.Text.Encoding.UTF8.GetString(buffer, 0, read);
            return text.Contains("<TS", StringComparison.Ordinal) ||
                text.Contains("<ts", StringComparison.Ordinal);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
