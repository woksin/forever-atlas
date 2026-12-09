using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Goals.Gold.Reserving.Backup;

/// <summary>An explicit reserve for a character identified by its ID in the old workspace. A copy of the central export row.</summary>
internal sealed record CharacterGoldReserveBackup(Guid CharacterId, long? ReserveCopper);

/// <summary>
/// The explicit gold reserve of each character (ADR 0173). Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddCharacterGoldReserves</c> and the <c>CharacterGoldReserves</c> placement of <c>WorkspaceMerge</c>).
/// </summary>
[Scoped]
public sealed class CharacterGoldReservesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.CharacterGoldReserves;

    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 330, compare 410; no shape, typed or admission check existed.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], WorkspaceImportLimits.MaxCharacters, WorkspaceBackupLegacy.CapOrder("characterGoldReserves"))];

    // Legacy: one reserve per character, compared where the character lands and uncapped; the destination keeps its own reserve.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries) { Placement = BackupRowPlacement.Landed }];

    // The legacy export reported no limit for this section.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var rows = new List<CharacterGoldReserveBackup>();
        foreach (var character in context.Characters.Where(character => context.SelectedCharacterIds.Contains(character.Id)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await models.GetInstanceById<CharacterDetail>(character.Id).WaitAsync(cancellationToken) is { GoldReserveCopper: not null } detail &&
                detail.WorkspaceId == context.Workspace && detail.IsDemo == context.IsDemo)
                rows.Add(new(character.Id, detail.GoldReserveCopper));
        }

        return rows.Count == 0 ? null : JsonSerializer.SerializeToElement(rows.OrderBy(row => row.CharacterId).ToArray(), context.Json);
    }

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Select(entry => new BackupEntry(
        entry.CharacterId, string.Empty, JsonSerializer.Serialize(new object?[] { "reserve", entry.ReserveCopper }),
        JsonSerializer.SerializeToElement(entry, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.CharacterGoldReserveCharacterNotFound;
        if (Read(value, context.Json) is not { Length: > 0 } entries) return new([], 0, code) { Summaries = [] };
        if (!Valid(entries)) return new([], 0, code) { Refusal = $"The character gold reserves section {Invalid}" };

        var events = new List<EventForEventSourceId>();
        int notFound = 0, retired = 0;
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

            events.Add(new(character, new CharacterGoldReserveSet(entry.ReserveCopper)));
        }

        var warnings = new Dictionary<string, int>();
        if (notFound > 0) warnings[WorkspaceImportWarnings.CharacterGoldReserveCharacterNotFound] = notFound;
        if (retired > 0) warnings[WorkspaceImportWarnings.CharacterGoldReserveCharacterRetired] = retired;
        return new(events, 0, code) { Summaries = [new(Name, events.Count, entries.Length - events.Count)], Warnings = warnings };
    }

    static bool Valid(CharacterGoldReserveBackup[] entries)
    {
        if (entries.Length > WorkspaceImportLimits.MaxCharacters) return false;
        var seen = new HashSet<Guid>();
        return entries.All(entry => entry is { ReserveCopper: { } copper, CharacterId: var id } &&
            id != Guid.Empty && seen.Add(id) && CharacterGoldReserveSet.IsValid(copper));
    }

    // The file's reader binds names without regard to case.
    static CharacterGoldReserveBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<CharacterGoldReserveBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
