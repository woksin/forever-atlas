using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Characters.WeaponSkills.Tracking.Backup;

/// <summary>The trainer service name chosen for one character, identified by its ID in the exported workspace. A copy of the central export row.</summary>
internal sealed record TrackedWeaponTypeBackup(Guid CharacterId, string WeaponType)
{
    internal static bool Valid(TrackedWeaponTypeBackup[] entries) => entries.Length <= WorkspaceImportLimits.MaxCharacters &&
        entries.All(entry => entry is not null && entry.CharacterId != Guid.Empty && !string.IsNullOrWhiteSpace(entry.WeaponType) &&
            TrackedWeaponTypeSet.ValidInput(entry.WeaponType)) && entries.DistinctBy(entry => entry.CharacterId).Count() == entries.Length;
}

/// <summary>
/// The weapon type each character tracks. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddTrackedWeaponTypes</c>, the <c>TrackedWeaponTypes</c> placement of <c>WorkspaceMerge</c>); it has no admission check.
/// The key is omitted from the file when no character tracks one.
/// </summary>
[Scoped]
public sealed class TrackedWeaponTypesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string TypedRefusal = "The file contains invalid or duplicate tracked weapon types.";

    public string Name => WorkspaceImportSections.TrackedWeaponTypes;

    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 320, compare 400, typed validity 10.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], WorkspaceImportLimits.MaxCharacters, WorkspaceBackupLegacy.CapOrder("trackedWeaponTypes"))];

    // Legacy: a settings choice per character, placed where the character lands, routed rows kept; no capacity cap.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Settings) { Placement = BackupRowPlacement.LandedKeepRouted }];

    public string? Validate(JsonElement value, BackupValidationPhase phase)
    {
        if (phase != BackupValidationPhase.Typed) return null;
        try
        {
            return Read(value, new JsonSerializerOptions(JsonSerializerDefaults.Web)) is { } entries && !TrackedWeaponTypeBackup.Valid(entries) ? TypedRefusal : null;
        }
        catch (JsonException)
        {
            return TypedRefusal;
        }
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var rows = new List<TrackedWeaponTypeBackup>();
        foreach (var character in context.Characters)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await models.GetInstanceById<CharacterDetail>(character.Id).WaitAsync(cancellationToken) is { TrackedWeaponType: { } weaponType } detail &&
                detail.WorkspaceId == context.Workspace && detail.IsDemo == context.IsDemo)
                rows.Add(new(character.Id, weaponType));
        }

        return rows.Count == 0 ? null : JsonSerializer.SerializeToElement(rows.OrderBy(row => row.CharacterId).ToArray(), context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Select(entry => new BackupEntry(
        entry.CharacterId, string.Empty, JsonSerializer.Serialize(new object?[] { "weaponType", entry.WeaponType.Trim() }), JsonSerializer.SerializeToElement(entry, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.TrackedWeaponTypeCharacterUnavailable;
        if (Read(value, context.Json) is not { Length: > 0 } entries) return new([], 0, code) { Summaries = [] };
        if (!TrackedWeaponTypeBackup.Valid(entries)) return new([], 0, code) { Refusal = $"The tracked weapon types section {Invalid}" };

        var events = new List<EventForEventSourceId>();
        foreach (var entry in entries)
        {
            if (context.Entered(entry.CharacterId) is not { } character || context.IsRetiredHere(character)) continue;
            events.Add(new(character, new TrackedWeaponTypeSet(entry.WeaponType.Trim())));
        }

        // One event per restored entry, so the row counts the entries restored and the ones left out, each left out with the one warning.
        var skipped = entries.Length - events.Count;
        return new(events, 0, code)
        {
            Warnings = skipped > 0 ? new Dictionary<string, int> { [code] = skipped } : new Dictionary<string, int>(),
            Summaries = [new(Name, events.Count, skipped)]
        };
    }

    // The weapon types need no check of the destination when merging.
    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    // The file's reader binds names without regard to case.
    static TrackedWeaponTypeBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<TrackedWeaponTypeBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
