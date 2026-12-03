namespace BidiLint;

internal readonly record struct MarkupIssue(string Message, int Start, int Length);

// HTML/XML fragment tags inside a locale value. Text is ignored. Void HTML
// tags and self-closing tags are one empty element, so <br> and <br/> match.
// A "<" that is not a complete tag, such as "a < b", is not markup.
internal static class MarkupAnalyzer
{
    private static readonly HashSet<string> VoidTags = new(StringComparer.Ordinal)
    {
        "area", "base", "br", "col", "embed", "hr", "img", "input", "link",
        "meta", "source", "track", "wbr",
    };

    public static IReadOnlyList<MarkupIssue> FindUnbalanced(string value)
    {
        if (value.IndexOf('<') < 0) return Array.Empty<MarkupIssue>();

        var issues = new List<MarkupIssue>();
        _ = Read(value, issues);
        return issues;
    }

    public static MarkupIssue? FindMismatch(string baseValue, string targetValue, string baseCulture)
    {
        if (baseValue.IndexOf('<') < 0 && targetValue.IndexOf('<') < 0) return null;

        var baseIssues = new List<MarkupIssue>();
        var targetIssues = new List<MarkupIssue>();
        var baseTags = Read(baseValue, baseIssues);
        var targetTags = Read(targetValue, targetIssues);
        if (baseIssues.Count > 0 || targetIssues.Count > 0) return null;
        if (Same(baseTags, targetTags)) return null;

        var index = 0;
        while (index < baseTags.Count && index < targetTags.Count &&
               Same(baseTags[index], targetTags[index]))
        {
            index++;
        }

        var start = index < targetTags.Count ? targetTags[index].Start : 0;
        var length = index < targetTags.Count ? targetTags[index].Length : targetValue.Length;
        return new MarkupIssue(
            $"Markup tags differ from {baseCulture}: expected [{Display(baseTags)}], found [{Display(targetTags)}].",
            start,
            length);
    }

    private static bool Same(List<Tag> left, List<Tag> right)
    {
        if (left.Count != right.Count) return false;
        for (var i = 0; i < left.Count; i++)
        {
            if (!Same(left[i], right[i])) return false;
        }

        return true;
    }

    private static bool Same(Tag left, Tag right) =>
        left.Kind == right.Kind &&
        string.Equals(left.Name, right.Name, StringComparison.Ordinal);

    private static string Display(List<Tag> tags) =>
        string.Join(", ", tags.Select(tag => tag.Kind == TagKind.End ? "/" + tag.Name : tag.Name));

    private static List<Tag> Read(string value, List<MarkupIssue> issues)
    {
        var tags = new List<Tag>();
        var stack = new List<Tag>();
        var index = 0;
        while (index < value.Length)
        {
            if (value[index] != '<')
            {
                index++;
                continue;
            }

            if (!TryReadTag(value, index, out var token))
            {
                index++;
                continue;
            }

            index = token.End;
            if (token.IsEnd)
            {
                if (stack.Count == 0 || !string.Equals(stack[^1].Name, token.Name, StringComparison.Ordinal))
                {
                    var message = stack.Count == 0
                        ? $"Closing tag \"{token.Name}\" has no matching open tag."
                        : $"Closing tag \"{token.Name}\" does not match open tag \"{stack[^1].Name}\".";
                    issues.Add(new MarkupIssue(message, token.Start, token.End - token.Start));
                    continue;
                }

                stack.RemoveAt(stack.Count - 1);
                tags.Add(new Tag(TagKind.End, token.Name, token.Start, token.End - token.Start));
                continue;
            }

            var empty = token.SelfClosing || VoidTags.Contains(token.Name);
            tags.Add(new Tag(
                empty ? TagKind.Empty : TagKind.Start,
                token.Name,
                token.Start,
                token.End - token.Start));
            if (!empty)
            {
                stack.Add(new Tag(TagKind.Start, token.Name, token.Start, token.End - token.Start));
            }
        }

        foreach (var open in stack)
        {
            issues.Add(new MarkupIssue(
                $"Tag \"{open.Name}\" is not closed.",
                open.Start,
                open.Length));
        }

        return tags;
    }

    private static bool TryReadTag(string value, int index, out Token token)
    {
        token = default;
        var cursor = index + 1;
        var isEnd = false;
        if (cursor < value.Length && value[cursor] == '/')
        {
            isEnd = true;
            cursor++;
        }

        if (cursor >= value.Length || !char.IsLetter(value[cursor])) return false;
        var nameStart = cursor;
        cursor++;
        while (cursor < value.Length &&
               (char.IsLetterOrDigit(value[cursor]) || value[cursor] is '-' or '_' or '.' or ':'))
        {
            cursor++;
        }

        var name = value[nameStart..cursor].ToLowerInvariant();
        var quote = '\0';
        var selfClosing = false;
        while (cursor < value.Length)
        {
            var current = value[cursor];
            if (quote != '\0')
            {
                if (current == quote) quote = '\0';
                cursor++;
                continue;
            }

            if (current is '"' or '\'')
            {
                quote = current;
                cursor++;
                continue;
            }

            if (current == '>')
            {
                selfClosing = cursor > index && value[cursor - 1] == '/';
                token = new Token(index, cursor + 1, isEnd, selfClosing && !isEnd, name);
                return true;
            }

            cursor++;
        }

        return false;
    }

    private enum TagKind
    {
        Start,
        End,
        Empty,
    }

    private readonly record struct Tag(TagKind Kind, string Name, int Start, int Length);

    private readonly record struct Token(int Start, int End, bool IsEnd, bool SelfClosing, string Name);
}
