using System.Globalization;
using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Agenda.GuildPoints.Listing;
using ForeverAtlas.Agenda.GuildPoints.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Agenda.GuildPoints.Backup;

/// <summary>
/// The player-entered guild points history. Legacy: capture <c>GuildPointExport.From</c>, typed validation at 120, restore
/// <c>WorkspaceImportPlan.AddGuildPoints</c>, compare <c>WorkspaceMerge</c> (placed by the landing character, routed rows kept).
/// </summary>
[Scoped]
public sealed class GuildPointsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "guildPoints";

    public int MaximumEntries => GuildPointsBook.MaximumEntries;

    // The legacy step resolved characters through the identity rows alone.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 530, compare 570, typed validity 120; no admission and no raw shape check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy cap on the section's own array keeps its place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], MaximumEntries, WorkspaceBackupLegacy.CapOrder(Name))];

    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    // Placed by the landing character; unlike most placed rows a routed row stays (legacy Placed without skipRouted).
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, GuildPointsBook.MaximumEntries) { Placement = BackupRowPlacement.LandedKeepRouted }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<GuildPointsBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return From(book) is { } entries ? JsonSerializer.SerializeToElement(entries, context.Json) : null;
    }

    // The reader of the file, kept from Bind, which always runs before the typed check.
    JsonSerializerOptions? _reading;

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json)
    {
        _reading = Reading(json);
        value.Deserialize<Row[]>(_reading);
    }

    // Typed validity at the legacy position.
    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        phase == BackupValidationPhase.Typed && _reading is not null && value.Deserialize<Row[]>(_reading) is { } entries && !Valid(entries)
            ? "The file contains invalid or duplicate guild point entries."
            : null;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<Row[]>(Reading(side.Json)) ?? []).Where(row => row?.Balance is not null).Select(row => new BackupEntry(
            row.Balance.OwnerId.Value,
            JsonSerializer.Serialize(new { Guild = row.Balance.GuildKey(), row.Balance.Kind, Value = row.Balance.Value.Value.ToString("G29", CultureInfo.InvariantCulture), Time = row.TypedAt.UtcTicks }, side.Json),
            string.Empty, JsonSerializer.SerializeToElement(row, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.GuildPointsCharacterUnavailable;
        if (value.Deserialize<Row[]>(Reading(context.Json)) is not { Length: > 0 } entries) return new([], 0, code) { Summaries = [] };
        if (!Valid(entries)) return new([], 0, code) { Refusal = $"The guild points section {Invalid}" };

        var events = new List<EventForEventSourceId>();
        var skipped = 0;
        foreach (var entry in entries)
        {
            var owner = context.Entered(entry.Balance.OwnerId.Value);
            if (owner is null || context.IsRetiredHere(owner) || context.IsLinkedAway(entry.Balance.OwnerId.Value))
            {
                skipped++;
                continue;
            }

            var balance = entry.Balance.Normalized() with { OwnerId = owner };
            events.Add(new(context.Workspace, new GuildPointsRecorded(Balance: balance, TypedAt: entry.TypedAt.ToUniversalTime())));
        }

        // Each skipped entry is one occurrence of the single warning; the row is restored plus skipped.
        return new(events, skipped, code);
    }

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };

    // The file's shape of one entry; a slice-local copy of the central export row.
    internal sealed record Row(GuildPointBalance Balance, DateTimeOffset TypedAt);

    static Row[]? From(GuildPointsBook? book) => book?.Entries is { Length: > 0 } entries
        ? [.. entries.Select(entry => new Row(Balance: entry.Balance, TypedAt: entry.TypedAt))]
        : null;

    // Legacy GuildPointExport.Valid.
    static bool Valid(Row[] entries) => entries.Length <= GuildPointsBook.MaximumEntries &&
        entries.All(entry => entry is { Balance: { } balance } && balance.IsValid() && entry.TypedAt > DateTimeOffset.UnixEpoch) &&
        entries.Select(entry => new GuildPointEntry(Balance: entry.Balance, TypedAt: entry.TypedAt).Identity()).Distinct().Count() == entries.Length;
}
