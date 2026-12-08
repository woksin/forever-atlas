using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Watchlist.Backup;

/// <summary>The player's watchlist group names. Released together with <see cref="WatchlistSection"/>; the group-snapshot admission check stays central.</summary>
[Scoped]
public sealed class WatchlistGroupsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.WatchlistGroups;

    public int MaximumEntries => WatchlistGroups.MaximumGroups;

    public IReadOnlyList<string> DependsOn => [];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy cap row, at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules => [new([Name], WatchlistGroups.MaximumGroups, WorkspaceBackupLegacy.CapOrder("watchlistGroups"))];

    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WatchlistGroups.MaximumGroups) { Placement = BackupRowPlacement.Keyed }];

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var groups = (await models.GetInstanceById<WatchlistGroups>(WatchlistGroupsId.For(context.Workspace).Value).WaitAsync(cancellationToken))?.Groups ?? [];
        return groups.Length == 0 ? null : JsonSerializer.SerializeToElement(groups.OrderBy(group => group.Id).ToArray(), context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Read(value, side.Json) ?? []).Select(group => new BackupEntry(null, group.Id.ToString("N"), group.Name, JsonSerializer.SerializeToElement(group, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var incoming = Read(value, context.Json) ?? [];
        if (incoming.Length > WatchlistGroups.MaximumGroups) return Refused($"The watchlist groups section {Invalid}");
        var id = WatchlistGroupsId.For(context.Workspace);
        var seen = new HashSet<Guid>();
        var groups = (context.Live is { ValueKind: JsonValueKind.Array } held ? Read(held, context.Json) ?? [] : []).ToDictionary(group => group.Id);
        var events = new List<EventForEventSourceId>();
        foreach (var group in incoming)
        {
            if (group is null || group.Id == Guid.Empty || !seen.Add(group.Id) ||
                !WatchlistGroup.ValidName(group.Name, WatchlistGroup.MaximumNameLength))
                return Refused($"A watchlist group {Invalid}");
            var name = group.Name.Trim();
            groups[group.Id] = group with { Name = name };
            events.Add(new(id, new WatchlistGroupChanged(context.Workspace, group.Id, name)));
        }

        if (groups.Count > WatchlistGroups.MaximumGroups || groups.Values.Select(group => group.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() != groups.Count)
            return Refused($"The watchlist groups section {Invalid} Group names must be unique.");
        return new(events, 0, string.Empty)
        {
            Published = groups.ToDictionary(pair => pair.Key.ToString("D"), pair => pair.Value.Name),
            Summaries = incoming.Length > 0 ? [new(Name, incoming.Length, 0)] : []
        };
    }

    // The group snapshot and the entry checks are admitted centrally (Merging.cs, watchlist admission 50).
    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    // The file's reader binds names without regard to case.
    static WatchlistGroup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<WatchlistGroup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
