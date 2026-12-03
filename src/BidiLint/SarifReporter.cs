using System.Text.Json;
using System.Text.Json.Serialization;

namespace BidiLint;

// SARIF 2.1.0 for GitHub code scanning. Visible findings become results.
// Suppressed findings stay in the JSON report; they are not re-opened here.
internal static class SarifReporter
{
    public const string SpecVersion = "2.1.0";
    public const string SchemaUri =
        "https://raw.githubusercontent.com/oasis-tcs/sarif-spec/master/Schemata/sarif-schema-2.1.0.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Render(LintResult result)
    {
        var rules = RuleCatalog.All
            .OrderBy(rule => rule.Code, StringComparer.Ordinal)
            .ToList();
        var ruleIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < rules.Count; i++)
            ruleIndex[rules[i].Code] = i;

        var report = new SarifLog(
            SchemaUri,
            SpecVersion,
            [
                new SarifRun(
                    new SarifTool(new SarifDriver(
                        "BidiLint",
                        ToolInfo.Version,
                        "https://github.com/AbdullahHakima/bidilint",
                        rules.Select(ToRule).ToList())),
                    result.Diagnostics
                        .OrderBy(diagnostic => diagnostic, DiagnosticOrder.ByLocation)
                        .Select(diagnostic => ToResult(diagnostic, result.WorkingDirectory, ruleIndex))
                        .ToList()),
            ]);

        return JsonSerializer.Serialize(report, JsonOptions);
    }

    private static SarifRule ToRule(RuleMetadata rule) =>
        new(
            rule.Code,
            new SarifMessage(rule.Title),
            new SarifMessage(rule.Description),
            new SarifMessage(rule.Description),
            rule.HelpUri,
            new SarifDefaultConfiguration(LevelName(rule.DefaultSeverity)),
            new SarifRuleProperties(rule.Category, rule.Security ? ["security"] : null));

    private static SarifResult ToResult(
        Diagnostic diagnostic,
        string workingDirectory,
        Dictionary<string, int> ruleIndex)
    {
        var message = diagnostic.Key is null
            ? diagnostic.Message
            : $"{diagnostic.Message} [{diagnostic.Key}]";
        var related = diagnostic.Related?
            .Select(item => ToRelated(item, workingDirectory))
            .ToList();
        if (related is { Count: 0 }) related = null;

        return new SarifResult(
            diagnostic.Code,
            ruleIndex.TryGetValue(diagnostic.Code, out var index) ? index : null,
            LevelName(diagnostic.Severity),
            new SarifMessage(message),
            [ToLocation(diagnostic.FilePath, diagnostic.Span, workingDirectory)],
            related,
            diagnostic.Culture is null && diagnostic.Key is null
                ? null
                : new SarifResultProperties(diagnostic.Culture, diagnostic.Key));
    }

    private static SarifRelatedLocation ToRelated(RelatedDiagnostic related, string workingDirectory) =>
        new(
            new SarifMessage(related.Message),
            ToLocation(related.FilePath, related.Span, workingDirectory).PhysicalLocation);

    private static SarifLocation ToLocation(string? path, SourceSpan? span, string workingDirectory)
    {
        var relative = string.IsNullOrEmpty(path)
            ? "."
            : Path.GetRelativePath(workingDirectory, path).Replace('\\', '/');
        return new SarifLocation(new SarifPhysicalLocation(
            new SarifArtifactLocation(ToUri(relative)),
            ToRegion(span)));
    }

    private static SarifRegion? ToRegion(SourceSpan? span)
    {
        if (span is not { } value) return null;

        int? endLine = null;
        int? endColumn = null;
        if (value.End.Line != value.Start.Line || value.End.Column != value.Start.Column)
        {
            endLine = value.End.Line;
            endColumn = value.End.Column;
        }

        return new SarifRegion(value.Start.Line, value.Start.Column, endLine, endColumn);
    }

    private static string ToUri(string relative) =>
        string.Join('/', relative.Split('/').Select(Uri.EscapeDataString));

    private static string LevelName(DiagnosticSeverity severity) => severity switch
    {
        DiagnosticSeverity.Error => "error",
        DiagnosticSeverity.Warning => "warning",
        _ => "note",
    };

    private sealed record SarifLog(
        [property: JsonPropertyName("$schema")] string Schema,
        [property: JsonPropertyName("version")] string Version,
        [property: JsonPropertyName("runs")] IReadOnlyList<SarifRun> Runs);

    private sealed record SarifRun(
        [property: JsonPropertyName("tool")] SarifTool Tool,
        [property: JsonPropertyName("results")] IReadOnlyList<SarifResult> Results);

    private sealed record SarifTool(
        [property: JsonPropertyName("driver")] SarifDriver Driver);

    private sealed record SarifDriver(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("version")] string Version,
        [property: JsonPropertyName("informationUri")] string InformationUri,
        [property: JsonPropertyName("rules")] IReadOnlyList<SarifRule> Rules);

    private sealed record SarifRule(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("shortDescription")] SarifMessage ShortDescription,
        [property: JsonPropertyName("fullDescription")] SarifMessage FullDescription,
        [property: JsonPropertyName("help")] SarifMessage Help,
        [property: JsonPropertyName("helpUri")] string HelpUri,
        [property: JsonPropertyName("defaultConfiguration")] SarifDefaultConfiguration DefaultConfiguration,
        [property: JsonPropertyName("properties")] SarifRuleProperties Properties);

    private sealed record SarifDefaultConfiguration(
        [property: JsonPropertyName("level")] string Level);

    private sealed record SarifRuleProperties(
        [property: JsonPropertyName("category")] string Category,
        [property: JsonPropertyName("tags")] IReadOnlyList<string>? Tags);

    private sealed record SarifResult(
        [property: JsonPropertyName("ruleId")] string RuleId,
        [property: JsonPropertyName("ruleIndex")] int? RuleIndex,
        [property: JsonPropertyName("level")] string Level,
        [property: JsonPropertyName("message")] SarifMessage Message,
        [property: JsonPropertyName("locations")] IReadOnlyList<SarifLocation> Locations,
        [property: JsonPropertyName("relatedLocations")] IReadOnlyList<SarifRelatedLocation>? RelatedLocations,
        [property: JsonPropertyName("properties")] SarifResultProperties? Properties);

    private sealed record SarifResultProperties(
        [property: JsonPropertyName("culture")] string? Culture,
        [property: JsonPropertyName("key")] string? Key);

    private sealed record SarifRelatedLocation(
        [property: JsonPropertyName("message")] SarifMessage Message,
        [property: JsonPropertyName("physicalLocation")] SarifPhysicalLocation PhysicalLocation);

    private sealed record SarifLocation(
        [property: JsonPropertyName("physicalLocation")] SarifPhysicalLocation PhysicalLocation);

    private sealed record SarifPhysicalLocation(
        [property: JsonPropertyName("artifactLocation")] SarifArtifactLocation ArtifactLocation,
        [property: JsonPropertyName("region")] SarifRegion? Region);

    private sealed record SarifArtifactLocation(
        [property: JsonPropertyName("uri")] string Uri);

    private sealed record SarifRegion(
        [property: JsonPropertyName("startLine")] int StartLine,
        [property: JsonPropertyName("startColumn")] int StartColumn,
        [property: JsonPropertyName("endLine")] int? EndLine,
        [property: JsonPropertyName("endColumn")] int? EndColumn);

    private sealed record SarifMessage(
        [property: JsonPropertyName("text")] string Text);
}
