using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.Gear.GearSets.Backup;

/// <summary>The gear sets of one character as the backup file holds them. A copy of the central export row.</summary>
internal sealed record GearSetsBackup(SourceCharacterKey CharacterKey, CharacterName CharacterName, GearSet[] Sets);

/// <summary>
/// The imported gear sets per character. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddGearSets</c>, the gear rows of <c>WorkspaceMerge</c> and the <c>Exporting</c> gear set capture).
/// </summary>
[Scoped]
public sealed class GearSetsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const char Separator = '\u001f';

    public string Name => WorkspaceImportSections.GearSets;

    // Legacy WorkspaceImportLimits ("gearSets", MaxCharacters).
    public int MaximumEntries => WorkspaceImportLimits.MaxCharacters;

    // The legacy step resolved owners through the character key of the identities.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 30, compare 80; no admission, shape or typed check (the checks ran inside the restore step).
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The three legacy cap rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], WorkspaceImportLimits.MaxCharacters, WorkspaceBackupLegacy.CapOrder("gearSets")),
        new([Name, "*", "sets"], GearSetFile.MaxSets, WorkspaceBackupLegacy.CapOrder("gearSets", "*", "sets")),
        new([Name, "*", "sets", "*", "slots"], GearSetFile.HighestSlot + 1, WorkspaceBackupLegacy.CapOrder("gearSets", "*", "sets", "*", "slots"))
    ];

    // One choice for the whole section, one row per character and addon, never capped (legacy Rows without a cap).
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Settings) { Placement = BackupRowPlacement.Keyed }];

    // The legacy export never reported this section as over a limit.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var characters = new Dictionary<Guid, CharacterDetail>();
        foreach (var characterId in context.SelectedCharacterIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await models.GetInstanceById<CharacterDetail>(characterId).WaitAsync(cancellationToken) is { } character &&
                character.WorkspaceId == context.Workspace && character.IsDemo == context.IsDemo)
                characters[characterId] = character;
        }

        var rows = (await models.Current<CharacterGearSets>(sets => sets.WorkspaceId == context.Workspace).WaitAsync(cancellationToken))
            .Where(sets => characters.ContainsKey(sets.Id.Value))
            .Select(sets => new GearSetsBackup(KeyOf(characters[sets.Id.Value]), characters[sets.Id.Value].Name, [.. sets.Sets]))
            .Where(row => row.Sets.Length > 0).OrderBy(row => row.CharacterKey.Value, StringComparer.Ordinal).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // One entry per character and addon, as a gear set import replaces one addon's sets of one character.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Read(value, side.Json) ?? []).Where(owner => owner is not null).SelectMany(owner => (owner.Sets ?? []).GroupBy(set => set.Source)
            .Select(source => new BackupEntry(null, owner.CharacterKey.Value + Separator + (int)source.Key,
                JsonSerializer.Serialize(source.OrderBy(set => set.Name, StringComparer.Ordinal)
                    .Select(set => new object[] { set.Name, set.Slots.OrderBy(slot => slot.Slot).Select(slot => new object?[] { slot.Slot, slot.ItemId }).ToArray() }).ToArray()),
                JsonSerializer.SerializeToElement(owner with { Sets = [.. source] }, side.Json))))];

    // The taken rows of one character write one owner row holding the sets of every taken addon.
    public JsonElement Merge(IEnumerable<BackupEntry> selected)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartArray();
            foreach (var owner in selected.GroupBy(row => (Key: Property(row.Value, "characterKey"), Name: Property(row.Value, "characterName"))))
            {
                writer.WriteStartObject();
                foreach (var property in owner.First().Value.EnumerateObject().Where(property => !property.NameEquals("sets") && !property.Name.Equals("sets", StringComparison.OrdinalIgnoreCase)))
                    property.WriteTo(writer);
                writer.WritePropertyName("sets");
                writer.WriteStartArray();
                foreach (var set in owner.SelectMany(row => row.Value.EnumerateObject().Where(property => property.Name.Equals("sets", StringComparison.OrdinalIgnoreCase))
                    .SelectMany(property => property.Value.EnumerateArray())))
                    set.WriteTo(writer);
                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        return JsonDocument.Parse(stream.ToArray()).RootElement.Clone();
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (Read(value, context.Json) is not { } rows) return new([], 0, string.Empty) { Summaries = [] };
        var events = new List<EventForEventSourceId>();
        int restored = 0, skipped = 0, notFound = 0;
        foreach (var row in rows)
        {
            if (row is not { CharacterKey.Value: not null, Sets: { Length: > 0 and <= GearSetFile.MaxSets } } || !row.Sets.All(ValidGearSet))
                return new([], 0, string.Empty) { Refusal = $"The gear sets section {Invalid}" };
            var owners = context.CharactersByKey(row.CharacterKey.Value);
            if (owners.Count != 1)
            {
                skipped += row.Sets.Length;
                notFound++;
                continue;
            }

            // One observation per addon, as the gear set import records them; a later one replaces that addon's sets.
            foreach (var source in row.Sets.GroupBy(set => set.Source).OrderBy(group => group.Key))
            {
                events.Add(new(owners.Single(), new GearSetsObserved(context.Workspace, source.Key, source.Max(set => set.ObservedAt),
                    [.. source.Select(set => new ObservedGearSet(set.Name, set.Slots))])) { Occurred = source.Max(set => set.ImportedAt) });
            }

            restored += row.Sets.Length;
        }

        // The legacy row counts sets, not events, and its warning counts the unmatched owner rows.
        return new(events, 0, string.Empty)
        {
            Summaries = restored + skipped > 0 ? [new(Name, restored, skipped)] : [],
            Warnings = notFound > 0 ? new Dictionary<string, int> { [WorkspaceImportWarnings.GearSetsCharacterNotFound] = notFound } : new Dictionary<string, int>()
        };
    }

    static bool ValidGearSet(GearSet? set) => set is { Name.Length: > 0 and <= GearSetFile.MaxNameLength, Slots.Length: > 0 and <= GearSetFile.HighestSlot + 1 } &&
        Enum.IsDefined(set.Source) && !set.Name.Any(char.IsControl) &&
        set.Slots.All(slot => slot is { Slot: >= 0 and <= GearSetFile.HighestSlot, ItemId: null or > 0 }) &&
        set.Slots.Select(slot => slot.Slot).Distinct().Count() == set.Slots.Length;

    static SourceCharacterKey KeyOf(CharacterDetail character) =>
        character.SourceCharacterKey ?? new SourceCharacterKey(character.Id.Value.ToString("N"));

    static string Property(JsonElement owner, string name) =>
        owner.EnumerateObject().FirstOrDefault(property => property.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value.ToString();

    // The file's reader binds names without regard to case.
    static GearSetsBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<GearSetsBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
