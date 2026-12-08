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

namespace ForeverAtlas.Characters.Roster.Roles.Backup;

/// <summary>A non-empty set of player-assigned roles on an exported character, identified by its ID in the old workspace. A copy of the central export row.</summary>
internal sealed record CharacterRolesBackup(Guid CharacterId, CharacterRole[] Roles);

/// <summary>
/// The roles the player assigned to each character. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddCharacterRoles</c>, the <c>CharacterRoles</c> placement of <c>WorkspaceMerge</c>); it has no admission check.
/// </summary>
[Scoped]
public sealed class CharacterRolesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.CharacterRoles;

    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 310, compare 390.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The two legacy cap rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], WorkspaceImportLimits.MaxCharacters, WorkspaceBackupLegacy.CapOrder("characterRoles")),
        new([Name, "*", "roles"], CharacterRolesSet.MaximumRoles, WorkspaceBackupLegacy.CapOrder("characterRoles", "*", "roles"))
    ];

    // Legacy: a settings choice per character, placed where the character lands, routed rows kept; no capacity cap.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Settings) { Placement = BackupRowPlacement.LandedKeepRouted }];

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding, and the
    // validity of the assignments is refused when restoring.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var rows = new List<CharacterRolesBackup>();
        foreach (var character in context.Characters)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await models.GetInstanceById<CharacterDetail>(character.Id).WaitAsync(cancellationToken) is { Roles: { Length: > 0 } roles } detail &&
                detail.WorkspaceId == context.Workspace && detail.IsDemo == context.IsDemo)
                rows.Add(new(character.Id, roles));
        }

        return rows.Count == 0 ? null : JsonSerializer.SerializeToElement(rows.OrderBy(row => row.CharacterId).ToArray(), context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Select(entry => new BackupEntry(
        entry.CharacterId, string.Empty, Text("roles", (entry.Roles ?? []).Order().ToArray()), JsonSerializer.SerializeToElement(entry, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (Read(value, context.Json) is not { Length: > 0 } entries) return new([], 0, string.Empty) { Summaries = [] };
        if (!AreValid(entries)) return new([], 0, string.Empty) { Refusal = $"The character roles section {Invalid}" };

        var events = new List<EventForEventSourceId>();
        var notFound = 0;
        var retired = 0;
        foreach (var entry in entries)
        {
            if (context.Entered(entry.CharacterId) is not { } character)
            {
                notFound++;
                continue;
            }

            // Nothing is entered for a character that is archived, or that this merge archives or links away (ADR 0191).
            if (context.IsRetiredHere(character))
            {
                retired++;
                continue;
            }

            // The old character keeps its own roles, even if it will be archived or linked away by this import.
            events.Add(new(character, new CharacterRolesSet([.. entry.Roles.Order()])));
        }

        var warnings = new Dictionary<string, int>();
        if (notFound > 0) warnings[WorkspaceImportWarnings.CharacterRolesCharacterNotFound] = notFound;
        if (retired > 0) warnings[WorkspaceImportWarnings.CharacterRolesCharacterRetired] = retired;

        // One event per restored character, so the row counts the characters restored and those left out, as the legacy row did.
        return new(events, 0, string.Empty)
        {
            Warnings = warnings,
            Summaries = [new(Name, events.Count, entries.Length - events.Count)]
        };
    }

    // The roles need no check of the destination when merging.
    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static bool AreValid(CharacterRolesBackup[] entries) =>
        entries.Length <= WorkspaceImportLimits.MaxCharacters && entries.All(IsAssignment) &&
        entries.Select(entry => entry.CharacterId).Distinct().Count() == entries.Length;

    static bool IsAssignment(CharacterRolesBackup? entry) =>
        entry is { Roles.Length: > 0 } && entry.CharacterId != Guid.Empty && CharacterRolesSet.IsValid(entry.Roles);

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // The file's reader binds names without regard to case.
    static CharacterRolesBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<CharacterRolesBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
