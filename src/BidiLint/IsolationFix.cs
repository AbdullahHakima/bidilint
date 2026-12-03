namespace BidiLint;

// A safe replacement for one plain-text UnisolatedLatin run. The edit wraps
// the raw source slice, so escapes and surrounding punctuation stay put.
internal static class IsolationFix
{
    public const string Title = "Wrap in LRI..PDI";

    public static DiagnosticFix? TryCreate(LocaleEntry entry, ValueFinding finding)
    {
        if (!finding.Isolate || entry.ValueMap is null || entry.Span is not { } valueSpan)
            return null;

        SourceSpan mapped;
        try
        {
            mapped = entry.ValueMap.Map(finding.Start, finding.Length);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }

        // A span that covers the whole value token is the fallback used when
        // a format cannot map the run. Wrapping that span would include the
        // quotes or the key.
        if (mapped.Start.Offset <= valueSpan.Start.Offset ||
            mapped.End.Offset >= valueSpan.End.Offset ||
            mapped.End.Offset <= mapped.Start.Offset)
        {
            return null;
        }

        var text = entry.Document.Source.Text;
        if (mapped.End.Offset > text.Length) return null;

        var slice = text[mapped.Start.Offset..mapped.End.Offset];
        if (slice.Length == 0 ||
            slice.Contains('"') ||
            slice.Contains('\n') ||
            slice.Contains('\r') ||
            slice.Contains('<') ||
            slice.Contains('>'))
        {
            return null;
        }

        return new DiagnosticFix(
            Title,
            new[] { new TextEdit(mapped, $"{BidiScanner.Lri}{slice}{BidiScanner.Pdi}") });
    }
}
