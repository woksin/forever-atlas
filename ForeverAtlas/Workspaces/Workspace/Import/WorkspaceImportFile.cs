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
        nameof(WorkspaceExport.DropTargets), nameof(WorkspaceExport.GearSets), nameof(WorkspaceExport.RestockProfiles), nameof(WorkspaceExport.RestockTemplates), nameof(WorkspaceExport.ConsumableGroups),
        nameof(WorkspaceExport.MailRoutingRules), nameof(WorkspaceExport.DealPreferences),
        nameof(WorkspaceExport.NotificationDelivery), nameof(WorkspaceExport.CharacterIdentities),
        nameof(WorkspaceExport.GoldGoals), nameof(WorkspaceExport.CollectionGoals), nameof(WorkspaceExport.ReputationGoals),
        nameof(WorkspaceExport.GearUpgradeGoals), nameof(WorkspaceExport.TalentPlans), nameof(WorkspaceExport.RosterPlans), nameof(WorkspaceExport.AccountGoals),
        nameof(WorkspaceExport.Reminders), nameof(WorkspaceExport.SellPreferences), nameof(WorkspaceExport.Watchlist), nameof(WorkspaceExport.WatchlistGroups),
        nameof(WorkspaceExport.PriceSourcePreferences), nameof(WorkspaceExport.PlanningPreferences),
        nameof(WorkspaceExport.LevelingPreferences), nameof(WorkspaceExport.AccessibilityPreferences),
        nameof(WorkspaceExport.WeeklyReflections), nameof(WorkspaceExport.GoalDeadlineLead), nameof(WorkspaceExport.WeekBlocks), nameof(WorkspaceExport.SectionSourcePreferences),
        nameof(WorkspaceExport.CharacterIdentityDecisions), nameof(WorkspaceExport.CharacterRoles), nameof(WorkspaceExport.TrackedWeaponTypes), nameof(WorkspaceExport.ProfessionSpecializations), nameof(WorkspaceExport.WantedItems), nameof(WorkspaceExport.CharacterGoldReserves),
        nameof(WorkspaceExport.ProductionPlans), nameof(WorkspaceExport.CurrencyHistory), nameof(WorkspaceExport.PlaceNotes), nameof(WorkspaceExport.GdkpCash), nameof(WorkspaceExport.PvpBonusWeekNote),
        nameof(WorkspaceExport.CombatLogs), nameof(WorkspaceExport.GearTargets), nameof(WorkspaceExport.PrepWindows), nameof(WorkspaceExport.FarmSessions), nameof(WorkspaceExport.FarmRoutes), nameof(WorkspaceExport.OpportunityPlans), nameof(WorkspaceExport.SoftReserves),
        nameof(WorkspaceExport.GuildPoints), nameof(WorkspaceExport.PlayWindows), nameof(WorkspaceExport.OwnMailTransfers), nameof(WorkspaceExport.OpportunityLedgerLinks),
        nameof(WorkspaceExport.LootAddonHistory), nameof(WorkspaceExport.JournalNotes), nameof(WorkspaceExport.BuyRules), nameof(WorkspaceExport.EncounterPrepNotes),
        nameof(WorkspaceExport.AddonSetupVault), nameof(WorkspaceExport.ReputationTurnIns)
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
        refusal = Refuse(content, options, out var document, InDependencyOrder(sections ?? []));
        return document;
    }

    static IWorkspaceBackupSection[] InDependencyOrder(IEnumerable<IWorkspaceBackupSection> sections)
    {
        var pending = sections.ToDictionary(section => section.Name, StringComparer.OrdinalIgnoreCase);
        var completed = new HashSet<string>(HandledSections, StringComparer.OrdinalIgnoreCase);
        var ordered = new List<IWorkspaceBackupSection>();
        while (pending.Count != 0)
        {
            var next = pending.Values.Where(section => section.DependsOn.All(completed.Contains)).OrderBy(section => section.Name, StringComparer.Ordinal).FirstOrDefault()
                ?? throw new InvalidOperationException("Unknown or cyclic workspace backup dependency.");
            if (!completed.Add(next.Name)) throw new InvalidOperationException("Duplicate workspace backup section.");
            ordered.Add(next);
            pending.Remove(next.Name);
        }
        return [.. ordered];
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
            if (WorkspaceImportLimits.Exceeded(root) is { } oversized)
                return $"The section {oversized} holds more than can be imported, so nothing was imported.";
            if (Section(root, nameof(WorkspaceExport.ReputationTurnIns)) is { ValueKind: not JsonValueKind.Array })
                return "The reputation turn-ins section must be an array.";
            foreach (var translator in sections)
                if (Section(root, translator.Name) is { } section) translator.Validate(section);
            var export = root.Deserialize<WorkspaceExport>(new JsonSerializerOptions(options) { PropertyNameCaseInsensitive = true });
            if (export is null) return "The file is not a Forever Atlas workspace export.";
            if (export.TrackedWeaponTypes is { } weapons && !TrackedWeaponTypesExport.Valid(weapons))
                return "The file contains invalid or duplicate tracked weapon types.";
            if (export.ProfessionSpecializations is { } specializations && !ProfessionSpecializationsExport.Valid(specializations))
                return "The file contains invalid or duplicate profession specialization notes.";
            if (export.TalentPlans is { } plans && !TalentPlansExport.Valid(plans))
                return "The file contains invalid or duplicate talent plans.";
            if (export.ConsumableGroups is { } groups && !ConsumableGroupExport.Valid(groups))
                return "The consumable substitution groups section contains invalid or conflicting entries.";
            if (export.RosterPlans is { } roster && !RosterPlanExport.Valid(roster))
                return "The file contains invalid or duplicate roster plans.";
            if (export.AddonSetupVault is { } setups && !AddonSetupExport.Valid(setups))
                return "The file contains invalid or duplicate addon setup entries.";
            if (export.FarmRoutes is { } routes && !FarmRouteBackup.Valid(routes))
                return "The file contains invalid or duplicate farm routes or versions.";
            if (export.ReputationTurnIns is { } turnIns && !TurnInRecipeBackup.Valid(turnIns))
                return "The file contains invalid or duplicate reputation turn-in recipes.";
            if (export.EncounterPrepNotes is { } encounterNotes && !EncounterPrepNoteBackup.Valid(encounterNotes))
                return "The file contains invalid or duplicate encounter prep notes.";
            if (export.SoftReserves is { } reserves && !SoftReserveExport.Valid(reserves))
                return "The file contains invalid or duplicate soft reserves.";
            if (export.LootAddonHistory is { } loot && !LootAddonExport.Valid(loot))
                return "The file contains invalid or duplicate loot addon history.";
            if (export.GuildPoints is { } guildPoints && !GuildPointExport.Valid(guildPoints))
                return "The file contains invalid or duplicate guild point entries.";
            document = new(export, UnknownSectionsAmong(names.Except(sections.Select(section => section.Name), StringComparer.OrdinalIgnoreCase)), FingerprintOf(content)) { Translators = sections };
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
