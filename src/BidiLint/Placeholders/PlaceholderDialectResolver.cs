namespace BidiLint;

// Path overrides are matched in config order against the file path relative
// to the config directory. The first match wins. Files that match nothing
// keep placeholderDialects.
internal static class PlaceholderDialectResolver
{
    public static PlaceholderDialect Resolve(LintConfig config, string filePath)
    {
        if (config.DialectOverrides.Count == 0) return config.PlaceholderDialect;

        var root = config.ConfigDirectory ?? Directory.GetCurrentDirectory();
        var relative = Path.GetRelativePath(root, filePath).Replace('\\', '/');
        foreach (var rule in config.DialectOverrides)
        {
            if (rule.Pattern.IsMatch(relative)) return rule.Dialect;
        }

        return config.PlaceholderDialect;
    }
}
