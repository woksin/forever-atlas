using ForeverAtlas.Workspaces.Workspace.Backup;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>
/// A workspace export file that was read and passed the checks on the file as a whole.
/// </summary>
/// <param name="Export">The sections the importer handles.</param>
/// <param name="UnknownSections">Top-level sections of the file the importer does not handle. They are reported, never imported.</param>
/// <param name="Fingerprint">SHA-256 of the file's text, which identifies the same file when it is chosen again.</param>
public sealed record WorkspaceImportDocument(WorkspaceExport Export, string[] UnknownSections, string Fingerprint)
{
    internal IWorkspaceBackupSection[] Translators { get; init; } = [];

    /// <summary>The options the reader bound every section with; restore and the event-budget check use the same ones.</summary>
    internal JsonSerializerOptions Json { get; init; } = JsonSerializerOptions.Web;
}

/// <summary>
/// Reads the file the workspace export writes (ADR 0136). Nothing is trusted: the size, the JSON, the schema
/// version and the section names are checked before any section is looked at.
/// </summary>
public static class WorkspaceImportFile
{
    /// <summary>Largest file accepted, the same cap the other uploads use.</summary>
    public const int MaxBytes = 16 * 1024 * 1024;

    /// <summary>The newest export schema this version reads. Version 1 files hold the same sections, fewer of them.</summary>
    public const int NewestSchemaVersion = 2;

    /// <summary>
    /// The top-level sections the importer reads. A section of <see cref="WorkspaceExport"/> that is missing here would
    /// be reported as unknown instead of silently dropped.
    /// </summary>
    public static readonly string[] HandledSections =
    [
        nameof(WorkspaceExport.SchemaVersion), nameof(WorkspaceExport.IsDemo), nameof(WorkspaceExport.AccountExports),
        nameof(WorkspaceExport.CharacterIdentities), nameof(WorkspaceExport.CharacterIdentityDecisions), nameof(WorkspaceExport.CurrencyHistory)
    ];

    /// <summary>
    /// Reads the file.
    /// </summary>
    /// <param name="content">The file's text.</param>
    /// <param name="options">The serializer options the export was written with.</param>
    /// <param name="refusal">Why the file was refused, when it was.</param>
    /// <returns>The document, or null when the file was refused.</returns>
    public static WorkspaceImportDocument? Read(string? content, JsonSerializerOptions options, out string? refusal, IEnumerable<IWorkspaceBackupSection>? sections = null)
    {
        refusal = Refuse(content, options, out var document, WorkspaceBackupSectionOrder.OrderSections(sections ?? [], HandledSections));
        return document;
    }

    /// <summary>The top-level sections of a file the importer does not handle, in name order.</summary>
    /// <param name="sections">The top-level property names of the file.</param>
    public static string[] UnknownSectionsAmong(IEnumerable<string> sections) =>
        [.. sections.Where(name => !HandledSections.Contains(name, StringComparer.OrdinalIgnoreCase)).Order(StringComparer.Ordinal)];

    /// <summary>SHA-256 of a file's text. Two exports of one workspace differ, so this identifies a file, not a workspace.</summary>
    /// <param name="content">The file's text.</param>
    public static string FingerprintOf(string content) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    static string? Refuse(string? content, JsonSerializerOptions options, out WorkspaceImportDocument? document, IWorkspaceBackupSection[] sections)
    {
        document = null;
        if (string.IsNullOrWhiteSpace(content)) return "The file is empty.";
        if (content.Length > MaxBytes || Encoding.UTF8.GetByteCount(content) > MaxBytes)
            return $"The file is larger than {MaxBytes / (1024 * 1024)} MB, which is more than can be imported.";
        try
        {
            var utf8 = Encoding.UTF8.GetBytes(content);
            if (ImportJsonLimits.Refusal(utf8, workspaceBackup: true) is { } refusal)
                return refusal == ImportJsonLimits.InvalidJson ? "The file could not be read as a Forever Atlas workspace export." : refusal;
            using var json = JsonDocument.Parse(utf8, new JsonDocumentOptions { MaxDepth = ImportJsonLimits.MaximumDepth });
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return "The file is not a Forever Atlas workspace export.";
            var names = root.EnumerateObject().Take(WorkspaceImportLimits.MaxSections + 1).Select(property => property.Name).ToArray();
            if (names.Length > WorkspaceImportLimits.MaxSections) return "The workspace export contains too many sections.";
            if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Length) return "The file repeats a section.";
            if (RepeatsAProperty(root, 0)) return "The file repeats a property.";
            if (Section(root, nameof(WorkspaceExport.SchemaVersion)) is not { ValueKind: JsonValueKind.Number } versionValue ||
                !versionValue.TryGetInt32(out var version) ||
                Section(root, nameof(WorkspaceExport.AccountExports)) is not { ValueKind: JsonValueKind.Array })
                return "The file is not a Forever Atlas workspace export.";
            if (version > NewestSchemaVersion)
                return $"The file uses export schema {version}. This version of Forever Atlas reads up to schema {NewestSchemaVersion}; update before importing it.";
            if (version < 1) return "The file is not a Forever Atlas workspace export.";
            if (Section(root, nameof(WorkspaceExport.IsDemo)) is not null and not { ValueKind: JsonValueKind.False })
                return "Demo workspaces are not imported. Load the demo workspace again instead.";
            if (WorkspaceImportLimits.Exceeded(root, sections.SelectMany(section => section.CapRules)) is { } oversized)
                return $"The section {oversized} holds more than can be imported, so nothing was imported.";
            // Phase 1, before the file is deserialized: the raw shape checks, in position order. A discovered section sits where the legacy step it replaces ran.
            var shapeChecks = new List<(int Position, Func<string?> Check)>();
            shapeChecks.AddRange(sections.Where(section => section.Position.Shape >= 0 && Section(root, section.Name) is not null)
                .Select<IWorkspaceBackupSection, (int Position, Func<string?> Check)>(section => (section.Position.Shape, () => section.Validate(Section(root, section.Name)!.Value, BackupValidationPhase.Shape))));
            if (shapeChecks.OrderBy(check => check.Position).Select(check => check.Check()).FirstOrDefault(text => text is not null) is { } malformed) return malformed;
            // Phase 2: deserialize.
            var reading = new JsonSerializerOptions(options) { PropertyNameCaseInsensitive = true };
            var export = root.Deserialize<WorkspaceExport>(reading);
            if (export is null) return "The file is not a Forever Atlas workspace export.";
            // An explicit null is an absent section from here on: it is not bound, checked, previewed or restored. The raw shape checks above saw it.
            var absent = sections.Where(section => Section(root, section.Name) is not { ValueKind: not JsonValueKind.Null }).Select(section => section.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var name in absent) export.FeatureSections.Remove(name);
            foreach (var section in sections.Where(section => !absent.Contains(section.Name)))
                section.Bind(Section(root, section.Name)!.Value, reading);
            // Phase 3, typed validity, in position order.
            var typedChecks = new List<(int Position, Func<string?> Check)>();
            typedChecks.AddRange(sections.Where(section => section.Position.Typed >= 0 && !absent.Contains(section.Name) && Section(root, section.Name) is not null)
                .Select<IWorkspaceBackupSection, (int Position, Func<string?> Check)>(section => (section.Position.Typed, () => section.Validate(Section(root, section.Name)!.Value, BackupValidationPhase.Typed))));
            if (typedChecks.OrderBy(check => check.Position).Select(check => check.Check()).FirstOrDefault(text => text is not null) is { } invalid) return invalid;
            document = new(export, UnknownSectionsAmong(names.Except(sections.Select(section => section.Name), StringComparer.OrdinalIgnoreCase)), FingerprintOf(content)) { Translators = sections, Json = reading };
            return null;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException or NotSupportedException or ArgumentException)
        {
            return "The file could not be read as a Forever Atlas workspace export.";
        }
    }

    // The reader binds names without regard to case, so two spellings of one name would be last-wins. The walk visits each
    // value once and the parser has already bounded the depth and size.
    static bool RepeatsAProperty(JsonElement node, int depth)
    {
        if (depth > ImportJsonLimits.MaximumDepth) return true;
        switch (node.ValueKind)
        {
            case JsonValueKind.Object:
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var property in node.EnumerateObject())
                {
                    if (!names.Add(property.Name) || RepeatsAProperty(property.Value, depth + 1)) return true;
                }

                return false;
            case JsonValueKind.Array:
                return node.EnumerateArray().Any(child => RepeatsAProperty(child, depth + 1));
            default:
                return false;
        }
    }

    internal static JsonElement? Section(JsonElement root, string name)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return property.Value;
        }

        return null;
    }
}
