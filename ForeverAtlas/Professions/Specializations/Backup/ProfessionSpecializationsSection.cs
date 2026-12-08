using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Professions.Specializations.Backup;

/// <summary>The player's specialization notes for one character, by the original workspace's character identity. A copy of the central export row.</summary>
internal sealed record ProfessionSpecializationsBackup(Guid CharacterId, ProfessionSpecialization[] Entries)
{
    internal static bool Valid(ProfessionSpecializationsBackup[] entries) => entries.Length <= WorkspaceImportLimits.MaxCharacters &&
        entries.All(entry => entry is not null && entry.IsValid()) && entries.Select(entry => entry.CharacterId).Distinct().Count() == entries.Length;

    bool IsValid() => CharacterId != Guid.Empty && Entries is { Length: > 0 and <= CharacterSpecializations.MaximumEntries } &&
        Entries.All(entry => entry is not null && entry.IsValid()) &&
        Entries.Select(entry => entry.ProfessionKey).Distinct(StringComparer.Ordinal).Count() == Entries.Length;

    internal ProfessionSpecialization[] CanonicalEntries() => [.. Entries.OrderBy(entry => entry.ProfessionKey, StringComparer.Ordinal)];
}

/// <summary>
/// The profession specialization notes of each character. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddProfessionSpecializations</c>, the <c>Placed</c> compare in <c>WorkspaceMerge</c> and the admission check of <c>Merging</c>).
/// </summary>
[Scoped]
public sealed class ProfessionSpecializationsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string InvalidFile = "The file contains invalid or duplicate profession specialization notes.";

    // Lenient on enum spelling: the application's own options already vetted the file in Bind.
    static readonly JsonSerializerOptions Lenient = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public string Name => WorkspaceImportSections.ProfessionSpecializations;

    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 170, compare 180, admission 40, typed validity 20.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy caps, repeated exactly.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        Cap(WorkspaceImportLimits.MaxCharacters, "professionSpecializations"),
        Cap(CharacterSpecializations.MaximumEntries, "professionSpecializations", "*", "entries")
    ];

    // Legacy: one note set per character, kept or skipped as a whole, compared where the character lands; routed rows are kept.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Settings, WorkspaceImportLimits.MaxCharacters) { Placement = BackupRowPlacement.LandedKeepRouted }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var workspace = context.Workspace;
        var rows = (await models.Current<CharacterSpecializations>(row => row.WorkspaceId == workspace).WaitAsync(cancellationToken))
            .Where(row => row.Entries.Length > 0 && context.SelectedCharacterIds.Contains(row.Id.Value))
            .Select(row => new ProfessionSpecializationsBackup(row.Id.Value, row.Entries)).OrderBy(row => row.CharacterId).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<ProfessionSpecializationsBackup[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase)
    {
        if (phase != BackupValidationPhase.Typed) return null;
        try
        {
            return value.Deserialize<ProfessionSpecializationsBackup[]>(Lenient) is { } rows && !ProfessionSpecializationsBackup.Valid(rows) ? InvalidFile : null;
        }
        catch (JsonException)
        {
            return InvalidFile;
        }
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<ProfessionSpecializationsBackup[]>(Reading(side.Json)) ?? []).Select(row => new BackupEntry(
            row.CharacterId, string.Empty, JsonSerializer.Serialize(new object?[] { row.CanonicalEntries() }),
            JsonSerializer.SerializeToElement(row, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    // A character's notes merge only onto a character that is new or active in this workspace and holds none, guarded against edits since the preview.
    public async Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        foreach (var source in events.Where(entry => entry.Event is ProfessionSpecializationRecorded).Select(entry => entry.EventSourceId.Value).Distinct())
        {
            var characterId = new CharacterId(Guid.Parse(source));
            var character = await WorkspaceMergeChecks.Execute<CharacterDetailMergeStatus>(pipeline, new CheckCharacterDetailMergeEligibility(workspace, characterId), cancellationToken);
            var alreadyIndexed = WorkspaceContents.OwnsCharacter(contents, characterId);
            var isNew = !alreadyIndexed && character == CharacterDetailMergeStatus.Missing;
            var isActive = alreadyIndexed && character == CharacterDetailMergeStatus.ActiveInWorkspace && contents.Id == workspace;
            if ((!isNew && !isActive) ||
                !await WorkspaceMergeChecks.Execute<bool>(pipeline, new CheckProfessionSpecializationMergeEligibility(characterId), cancellationToken))
                return ValidationResult.Error("The destination for profession specialization notes changed. Preview the merge again.");
        }

        return null;
    }

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.ProfessionSpecializationsCharacterUnavailable;
        if (value.Deserialize<ProfessionSpecializationsBackup[]>(context.Json) is not { Length: > 0 } entries) return new([], 0, code) { Summaries = [] };
        if (!ProfessionSpecializationsBackup.Valid(entries)) return new([], 0, code) { Refusal = $"The profession specializations section {Invalid}" };

        var owners = new HashSet<CharacterId>();
        var events = new List<EventForEventSourceId>();
        var restored = 0;
        foreach (var entry in entries)
        {
            var character = context.Entered(entry.CharacterId);
            if (character is null || context.IsRetiredHere(character) || context.IsLinkedAway(entry.CharacterId)) continue;
            if (!owners.Add(character)) return new([], 0, code) { Refusal = $"The profession specializations section {Invalid}" };

            foreach (var note in entry.CanonicalEntries()) events.Add(new(character, new ProfessionSpecializationRecorded(context.Workspace, note)));
            restored++;
        }

        // Several events per character, so the row counts the characters restored and left out, as the legacy row did; each one left out warns once.
        var skipped = entries.Length - restored;
        return new(events, 0, code)
        {
            Summaries = [new(Name, restored, skipped)],
            Warnings = skipped > 0 ? new Dictionary<string, int> { [code] = skipped } : new Dictionary<string, int>()
        };
    }

    static BackupCapRule Cap(int limit, params string[] path) => new(path, limit, WorkspaceBackupLegacy.CapOrder(path));

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };
}
