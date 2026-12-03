using System.Text;

namespace BidiLint;

// Edits collected from visible findings. They are applied from the end of
// each file so earlier offsets stay valid, and a file is written only when
// its bytes still match the copy that was linted.
internal sealed class FixPlan
{
    private static readonly byte[] Utf8Bom = [0xEF, 0xBB, 0xBF];

    private readonly List<FileEdit> _files;

    private FixPlan(List<FileEdit> files)
    {
        _files = files;
    }

    public int FileCount => _files.Count;

    public int EditCount => _files.Sum(file => file.Edits.Count);

    public static FixPlan Create(LintResult result)
    {
        var grouped = new Dictionary<string, FileBuilder>(StringComparer.Ordinal);
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.FilePath is null || diagnostic.Fixes is not { Count: > 0 })
                continue;

            var document = FindDocument(result, diagnostic.FilePath);
            if (document is null) continue;

            if (!grouped.TryGetValue(document.FilePath, out var builder))
            {
                builder = new FileBuilder(document);
                grouped.Add(document.FilePath, builder);
            }

            foreach (var fix in diagnostic.Fixes)
            {
                if (!string.Equals(fix.Title, IsolationFix.Title, StringComparison.Ordinal))
                    continue;

                foreach (var edit in fix.Edits)
                    builder.TryAdd(edit);
            }
        }

        var files = grouped.Values
            .Select(builder => builder.Build())
            .Where(file => file.Edits.Count > 0)
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .ToList();
        return new FixPlan(files);
    }

    public string RenderDiff(string workingDirectory)
    {
        var builder = new StringBuilder();
        foreach (var file in _files)
        {
            var relative = Path.GetRelativePath(workingDirectory, file.Path).Replace('\\', '/');
            var updated = Apply(file.OriginalText, file.Edits);
            builder.Append(UnifiedDiff.Render(relative, file.OriginalText, updated));
        }

        return builder.ToString();
    }

    public IReadOnlyList<string> Write()
    {
        var errors = new List<string>();
        foreach (var file in _files)
        {
            try
            {
                file.Write();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add($"Cannot write {file.Path}: {ex.Message}");
            }
        }

        return errors;
    }

    internal static string Apply(string text, IReadOnlyList<TextEdit> edits)
    {
        var ordered = edits
            .OrderByDescending(edit => edit.Span.Start.Offset)
            .ThenByDescending(edit => edit.Span.End.Offset)
            .ToList();
        var updated = text;
        var nextStart = int.MaxValue;
        foreach (var edit in ordered)
        {
            var start = edit.Span.Start.Offset;
            var end = edit.Span.End.Offset;
            if (start < 0 || end < start || end > updated.Length || end > nextStart)
                continue;

            updated = string.Concat(updated.AsSpan(0, start), edit.NewText, updated.AsSpan(end));
            nextStart = start;
        }

        return updated;
    }

    private static LocaleDocument? FindDocument(LintResult result, string path)
    {
        foreach (var document in result.Documents)
        {
            if (string.Equals(document.FilePath, path, StringComparison.Ordinal))
                return document;
        }

        return null;
    }

    private sealed class FileBuilder
    {
        private readonly LocaleDocument _document;
        private readonly List<TextEdit> _edits = new();

        public FileBuilder(LocaleDocument document)
        {
            _document = document;
        }

        public void TryAdd(TextEdit edit)
        {
            foreach (var existing in _edits)
            {
                if (edit.Span.Start.Offset < existing.Span.End.Offset &&
                    existing.Span.Start.Offset < edit.Span.End.Offset)
                {
                    return;
                }
            }

            _edits.Add(edit);
        }

        public FileEdit Build() => new(_document, _edits);
    }

    private sealed class FileEdit
    {
        private readonly byte[] _originalBytes;
        private readonly bool _bom;

        public FileEdit(LocaleDocument document, List<TextEdit> edits)
        {
            Path = document.FilePath;
            OriginalText = document.Source.Text;
            _originalBytes = document.Source.Bytes;
            Edits = edits;
            _bom = HasBom(Path);
        }

        public string Path { get; }
        public string OriginalText { get; }
        public List<TextEdit> Edits { get; }

        public void Write()
        {
            var bytes = File.ReadAllBytes(Path);
            var body = bytes.AsSpan().StartsWith(Utf8Bom) ? bytes.AsSpan(Utf8Bom.Length) : bytes.AsSpan();
            if (!body.SequenceEqual(_originalBytes))
                throw new IOException("The file changed after it was read, so it was left untouched.");

            var updated = Apply(OriginalText, Edits);
            if (updated == OriginalText) return;

            var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var payload = encoding.GetBytes(updated);
            if (_bom)
            {
                var withBom = new byte[Utf8Bom.Length + payload.Length];
                Utf8Bom.CopyTo(withBom, 0);
                payload.CopyTo(withBom, Utf8Bom.Length);
                payload = withBom;
            }

            var directory = System.IO.Path.GetDirectoryName(Path) ?? ".";
            var temporary = System.IO.Path.Combine(directory, "." + System.IO.Path.GetFileName(Path) + ".bidilint-tmp");
            try
            {
                File.WriteAllBytes(temporary, payload);
                File.Move(temporary, Path, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static bool HasBom(string path)
        {
            try
            {
                using var stream = File.OpenRead(path);
                Span<byte> prefix = stackalloc byte[3];
                var read = stream.Read(prefix);
                return read == 3 && prefix.SequenceEqual(Utf8Bom);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
