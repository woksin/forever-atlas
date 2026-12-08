using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Agenda.WeekPlan.Backup;

/// <summary>One planned week block as the backup file holds it. A copy of the central export row.</summary>
internal sealed record WeekBlockBackup(Guid Id, Guid? CharacterId, string Kind, string Title, string Day, int? StartMinute, int Minutes, string Source, DateTimeOffset PlacedAt)
{
    internal static WeekBlockBackup From(WeekBlock block) =>
        new(block.Id.Value, block.CharacterId?.Value, block.Kind, block.Title, block.Day, block.StartMinute, block.Minutes, block.Source, block.PlacedAt);
}

/// <summary>
/// The blocks the player planned on the Agenda week. Legacy: capture <c>WorkspaceExport.WeekBlocks</c> (Exporting.cs:325), restore
/// <c>WorkspaceImportPreferences.AddWeekBlocks</c>, compare <c>WorkspaceMerge.ComparePlayerEntries</c> (keyed rows, repeats shadowed,
/// rows the builder leaves out shown as differing).
/// </summary>
[Scoped]
public sealed class WeekBlocksSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.WeekBlocks;

    public int MaximumEntries => WorkspaceImportLimits.MaxWeekBlocks;

    // The legacy step resolved characters through the identity rows alone.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 290, compare 370; no raw shape or typed check existed.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], MaximumEntries, WorkspaceBackupLegacy.CapOrder(Name))];

    // Keyed by character, day, start, kind and title; a repeat of an earlier block of the file is shadowed.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxWeekBlocks) { Placement = BackupRowPlacement.Keyed, ShadowRepeats = true }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var blocks = (await models.Current<WeekBlock>(block => block.WorkspaceId == context.Workspace).WaitAsync(cancellationToken)).DistinctBy(block => block.Id);
        var rows = blocks.OrderBy(block => block.Day, StringComparer.Ordinal).ThenBy(block => block.StartMinute).ThenBy(block => block.Id.Value)
            .Select(WeekBlockBackup.From).ToArray();
        return rows.Length == 0 ? null : JsonSerializer.SerializeToElement(rows, context.Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // A malformed value is the unreadable-file refusal of the binding, as the legacy deserialization was.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Read(value, side.Json) ?? []).Where(block => block is not null).Select(block => new BackupEntry(
            block.CharacterId,
            Text(side.Who(block.CharacterId), block.Day, block.StartMinute, block.Kind, Normalised(block.Title)),
            Text((block.Title ?? string.Empty).Trim(), block.Minutes, block.Source),
            JsonSerializer.SerializeToElement(block, side.Json)))];

    // New rows the builder will not record (a character that is routed away or archived here) are shown as differing.
    public void Matched(string group, BackupMatchRows rows)
    {
        for (var index = 0; index < rows.Rows.Count; index++)
        {
            var row = rows.Rows[index];
            if (row.State == BackupMatchState.New && row.Incoming.Character is { } owner && rows.Lands(owner) is var landing &&
                (landing.Routed || landing.ArchivedHere))
                rows.Mark(index, BackupMatchState.Conflicting);
        }
    }

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var blocks = Read(value, context.Json) ?? [];
        if (blocks.Length > WorkspaceImportLimits.MaxWeekBlocks) return Refused($"The week plan section {Invalid}");
        int restored = 0, skipped = 0, notFound = 0, retired = 0;
        var events = new List<EventForEventSourceId>();
        var validator = new PlaceWeekBlockValidator();
        var seen = new HashSet<Guid>();
        foreach (var block in blocks)
        {
            if (block is null || block.Id == Guid.Empty || block.StartMinute is not { } startMinute || block.PlacedAt == default || !seen.Add(block.Id))
                return Refused($"A planned week block {Invalid}");
            var owner = block.CharacterId is { } raw ? context.Entered(raw) : null;
            // An empty character id reaches the validator as it is, so it is refused there and not counted as unknown.
            var place = new PlaceWeekBlock(context.Workspace, owner ?? (block.CharacterId is { } named ? named == Guid.Empty ? CharacterId.NotSet : CharacterId.New() : null),
                block.Kind, block.Title ?? string.Empty, block.Day, startMinute, block.Minutes, block.Source, null);
            if (!validator.Validate(place).IsValid) return Refused($"The planned week block \"{Shown(block.Title)}\" {Invalid}");
            if (block.CharacterId is not null && owner is null)
            {
                skipped++;
                notFound++;
                continue;
            }

            // A merge never moves a block to another character, and plans nothing for one that is off the roster.
            if (owner is { } placed && (context.IsLinkedAway(block.CharacterId) || context.IsRetiredHere(placed)))
            {
                skipped++;
                retired++;
                continue;
            }

            WeekBlockId id = ObservationIdentifier.For("imported-week-block", context.Workspace, context.Old(block.Id));
            events.AddRange(place.Events(id).Select(@event => At(@event, block.PlacedAt)));
            restored++;
        }

        var warnings = new Dictionary<string, int>();
        if (notFound > 0) warnings[WorkspaceImportWarnings.WeekBlockCharacterNotFound] = notFound;
        if (retired > 0) warnings[WorkspaceImportWarnings.WeekBlockCharacterRetired] = retired;
        return new(events, 0, string.Empty)
        {
            Warnings = warnings,
            Summaries = restored + skipped > 0 ? [new(Name, restored, skipped)] : []
        };
    }

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text, Summaries = [] };

    // Entered text keeps the time it was entered, as the read models show it.
    static EventForEventSourceId At(EventForEventSourceId @event, DateTimeOffset occurred) =>
        new(@event.EventSourceId, @event.Event) { Occurred = occurred };

    // Refusals quote the file; keep the quote short and on one line.
    static string Shown(string? text) =>
        string.Concat((text ?? string.Empty).Where(character => !char.IsControl(character)).Take(60));

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // The file's reader binds names without regard to case.
    static WeekBlockBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<WeekBlockBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
