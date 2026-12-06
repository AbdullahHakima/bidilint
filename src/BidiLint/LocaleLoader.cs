namespace BidiLint;

// Discovers locale files and turns them into LocaleDocuments through format
// adapters. Parsing never silently drops a candidate: invalid content,
// duplicate keys, and collisions become diagnostics.
public static class LocaleLoader
{
    private static readonly ILocaleAdapter[] Adapters =
    [
        new YamlAdapter(),
        new PropertiesAdapter(),
        new QtTsAdapter(),
        new FluentAdapter(),
        new XcstringsAdapter(),
        new XliffAdapter(),
        new AndroidAdapter(),
        new AppleStringsAdapter(),
        new ArbAdapter(),
        new PoAdapter(),
        new JsonCultureDirectoryAdapter(),
        new JsonFileAdapter(),
        new ResxAdapter(),
    ];

    public static LoadResult Load(
        IEnumerable<string> paths,
        string baseCulture = "en",
        string? workingDirectory = null) =>
        Load(paths, baseCulture, workingDirectory, LintConfig.Default);

    internal static LoadResult Load(
        IEnumerable<string> paths,
        string baseCulture,
        string? workingDirectory,
        LintConfig config)
    {
        var cwd = Path.GetFullPath(workingDirectory ?? Directory.GetCurrentDirectory());
        var normalizedBase = CultureTag.TryParse(baseCulture, out var baseTag)
            ? baseTag!.Name
            : baseCulture;

        PathFilter? filter = null;
        if (config.ConfigDirectory is not null &&
            (config.Include.Count > 0 || config.Exclude.Count > 0))
        {
            filter = new PathFilter(config.ConfigDirectory, config.Include, config.Exclude);
        }

        var configuredFiles = config.Files;
        var discovery = FileDiscovery.Discover(
            paths,
            cwd,
            filter,
            configuredFiles.Select(file => file.FullPath));
        var result = new LoadResult { WorkingDirectory = cwd };
        result.Diagnostics.AddRange(discovery.Diagnostics);
        result.CandidateFiles.AddRange(discovery.Files.Select(file => file.FullPath));

        // Parse files independently, then merge in discovery order so diagnostics
        // stay stable. Adapters do not share mutable state across Load calls.
        var parsed = new ParsedFile[discovery.Files.Count];
        var concurrency = Math.Clamp(Environment.ProcessorCount, 1, 8);
        try
        {
            Parallel.For(
                0,
                discovery.Files.Count,
                new ParallelOptions { MaxDegreeOfParallelism = concurrency },
                index =>
                {
                    parsed[index] = ParseFile(
                        discovery.Files[index],
                        configuredFiles,
                        cwd,
                        normalizedBase,
                        config);
                });
        }
        catch (AggregateException ex) when (ex.InnerExceptions.Count == 1)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerExceptions[0]).Throw();
        }

        foreach (var file in parsed)
        {
            result.Diagnostics.AddRange(file.Diagnostics);
            result.Documents.AddRange(file.Documents);
        }

        result.Documents.Sort((left, right) =>
            string.Compare(left.FilePath, right.FilePath, StringComparison.Ordinal));
        return result;
    }

    private static ParsedFile ParseFile(
        DiscoveredFile file,
        IReadOnlyList<ConfiguredFile> configuredFiles,
        string workingDirectory,
        string baseCulture,
        LintConfig config)
    {
        var parsed = new ParsedFile();
        var configured = configuredFiles.FirstOrDefault(configuredFile =>
            PathComparer.Equals(configuredFile.FullPath, file.FullPath));

        if (configured is not null)
        {
            var configuredIdentity = new LocaleIdentity(
                configured.FullPath,
                configured.Culture,
                configured.ResourceSet,
                FormatForExtension(configured.FullPath));
            var configuredDocument = LoadConfigured(configuredIdentity, parsed.Diagnostics);
            if (configuredDocument is not null) parsed.Documents.Add(configuredDocument);
            return parsed;
        }

        ILocaleAdapter? adapter = null;
        LocaleIdentity? identity = null;
        foreach (var candidate in Adapters)
        {
            identity = candidate.Identify(
                file.FullPath,
                workingDirectory,
                baseCulture,
                config.LayoutNames);
            if (identity is null) continue;
            adapter = candidate;
            break;
        }

        if (identity is null || adapter is null)
        {
            if (file.IsExplicit) AddUnidentified(parsed.Diagnostics, file);
            return parsed;
        }

        try
        {
            if (adapter is IMultiCultureAdapter multi)
                parsed.Documents.AddRange(multi.LoadCultures(identity, parsed.Diagnostics));
            else
            {
                var document = adapter.Load(identity, parsed.Diagnostics);
                if (document is not null) parsed.Documents.Add(document);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            parsed.Diagnostics.Add(new Diagnostic(
                DiagnosticCodes.UnreadablePath,
                DiagnosticSeverity.Error,
                $"Cannot read file: {ex.Message}",
                file.FullPath,
                Culture: identity.Culture));
        }

        return parsed;
    }

    private static LocaleDocument? LoadConfigured(
        LocaleIdentity identity,
        List<Diagnostic> diagnostics)
    {
        try
        {
            return Path.GetExtension(identity.FilePath).ToLowerInvariant() switch
            {
                ".json" => LoadJson(identity, diagnostics),
                ".arb" => new ArbAdapter().Load(identity, diagnostics),
                ".resx" => new ResxAdapter().Load(identity, diagnostics),
                ".xml" => new AndroidAdapter().Load(identity, diagnostics),
                ".strings" => new AppleStringsAdapter().Load(identity, diagnostics),
                ".po" or ".pot" => new PoAdapter().Load(identity, diagnostics),
                ".xlf" or ".xliff" => new XliffAdapter().Load(identity, diagnostics),
                ".xcstrings" => new XcstringsAdapter().Load(identity, diagnostics),
                ".yml" or ".yaml" => new YamlAdapter().Load(identity, diagnostics),
                ".properties" => new PropertiesAdapter().Load(identity, diagnostics),
                ".ts" => new QtTsAdapter().Load(identity, diagnostics),
                ".ftl" => new FluentAdapter().Load(identity, diagnostics),
                _ => null,
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            diagnostics.Add(new Diagnostic(
                DiagnosticCodes.UnreadablePath,
                DiagnosticSeverity.Error,
                $"Cannot read file: {ex.Message}",
                identity.FilePath,
                Culture: identity.Culture));
            return null;
        }
    }

    private static LocaleDocument? LoadJson(
        LocaleIdentity identity,
        List<Diagnostic> diagnostics)
    {
        var source = JsonLocaleFile.Read(identity.FilePath, identity.Culture, diagnostics);
        if (source is null) return null;

        return JsonLocaleParser.Parse(
            identity.FilePath,
            identity.Culture,
            identity.ResourceSet,
            source,
            diagnostics);
    }

    private static LocaleFormat FormatForExtension(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".json" => LocaleFormat.Json,
            ".arb" => LocaleFormat.Arb,
            ".resx" => LocaleFormat.Resx,
            ".xml" => LocaleFormat.Android,
            ".strings" => LocaleFormat.AppleStrings,
            ".po" or ".pot" => LocaleFormat.Po,
            ".xlf" or ".xliff" => LocaleFormat.Xliff,
            ".xcstrings" => LocaleFormat.Xcstrings,
            ".yml" or ".yaml" => LocaleFormat.Yaml,
            ".properties" => LocaleFormat.Properties,
            ".ts" => LocaleFormat.QtTs,
            ".ftl" => LocaleFormat.Fluent,
            _ => LocaleFormat.Json,
        };

    private static void AddUnidentified(List<Diagnostic> diagnostics, DiscoveredFile file)
    {
        if (Path.GetExtension(file.FullPath).Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            diagnostics.Add(new Diagnostic(
                DiagnosticCodes.CultureNotFound,
                DiagnosticSeverity.Error,
                $"Cannot read a culture from the file name \"{Path.GetFileName(file.FullPath)}\". Use a name such as en.json, ar-EG.json, or place it under locales/<culture>/.",
                file.FullPath));
            return;
        }

        diagnostics.Add(new Diagnostic(
            DiagnosticCodes.UnsupportedFile,
            DiagnosticSeverity.Error,
            "No supported locale layout matched this file. Expected JSON, .resx, Android res/values XML, Apple .strings, gettext .po/.pot, or Flutter .arb.",
            file.FullPath));
    }

    private static StringComparer PathComparer =>
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private sealed class ParsedFile
    {
        public List<LocaleDocument> Documents { get; } = new();
        public List<Diagnostic> Diagnostics { get; } = new();
    }
}
