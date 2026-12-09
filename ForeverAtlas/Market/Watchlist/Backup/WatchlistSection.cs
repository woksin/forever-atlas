using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Watchlist.Adding;
using ForeverAtlas.Market.Watchlist.AlertThreshold;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Watchlist.Backup;

/// <summary>One watched item in one market scope, with its alert band, as the backup file holds it. A copy of the central export row.</summary>
internal sealed record WatchlistEntryBackup(string MarketKey, int ItemId, long? AlertBelowCopper, long? AlertAboveCopper, DateTimeOffset AddedAt)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WatchlistOrganization? Organization { get; init; }

    internal static WatchlistEntryBackup From(WatchlistEntry entry, IReadOnlySet<Guid> activeGroups)
    {
        var organization = entry.Organization is { } stored
            ? stored with { GroupIds = [.. stored.GroupIds.Where(activeGroups.Contains)] }
            : null;
        return new(entry.MarketKey.Value, entry.ItemId, entry.AlertBelowCopper, entry.AlertAboveCopper, entry.AddedAt)
        {
            Organization = organization is { IsEmpty: false } ? organization : null
        };
    }
}

/// <summary>The watched items. Released together with <see cref="WatchlistGroupsSection"/>; the group-snapshot and entry admission checks stay central.</summary>
[Scoped]
public sealed class WatchlistSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.Watchlist;

    public int MaximumEntries => WorkspaceImportLimits.MaxWatchlistEntries;

    public IReadOnlyList<string> DependsOn => [WorkspaceImportSections.WatchlistGroups];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The three legacy cap rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], WorkspaceImportLimits.MaxWatchlistEntries, WorkspaceBackupLegacy.CapOrder("watchlist")),
        new([Name, "*", "organization", "groupIds"], WatchlistOrganization.MaximumGroupsPerItem,
            WorkspaceBackupLegacy.CapOrder("watchlist", "*", "organization", "groupIds")),
        new([Name, "*", "organization", "tags"], WatchlistOrganization.MaximumTagsPerItem,
            WorkspaceBackupLegacy.CapOrder("watchlist", "*", "organization", "tags"))
    ];

    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxWatchlistEntries) { Placement = BackupRowPlacement.Keyed }];

    // No raw shape or typed check existed: a malformed value is the unreadable-file refusal of the binding.
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var groups = (await models.GetInstanceById<WatchlistGroups>(WatchlistGroupsId.For(context.Workspace).Value).WaitAsync(cancellationToken))?.Groups ?? [];
        var active = groups.Select(group => group.Id).ToHashSet();
        var watched = (await models.Current<WatchlistEntry>(entry => entry.WorkspaceId == context.Workspace).WaitAsync(cancellationToken)).DistinctBy(entry => entry.Id);
        var entries = watched.OrderBy(entry => entry.MarketKey.Value, StringComparer.Ordinal).ThenBy(entry => entry.ItemId)
            .Select(entry => WatchlistEntryBackup.From(entry, active)).ToArray();
        return entries.Length == 0 ? null : JsonSerializer.SerializeToElement(entries, context.Json);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Select(entry => new BackupEntry(null,
        Text(entry.MarketKey, entry.ItemId),
        Text(entry.AlertBelowCopper, entry.AlertAboveCopper,
            entry.Organization is { } organization ? JsonSerializer.Serialize(organization.Canonical(), side.Json) : null),
        JsonSerializer.SerializeToElement(entry, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var entries = Read(value, context.Json) ?? [];
        if (entries.Length > WorkspaceImportLimits.MaxWatchlistEntries) return Refused($"The watchlist section {Invalid}");
        // The groups the entries may name: those the file restores and, in a merge, those the destination holds.
        var groupIds = new HashSet<Guid>();
        foreach (var key in context.Published(WorkspaceImportSections.WatchlistGroups).Keys)
            if (Guid.TryParse(key, out var published)) groupIds.Add(published);
        if (context.Merge?.Live(WorkspaceImportSections.WatchlistGroups) is { ValueKind: JsonValueKind.Array } held)
            foreach (var group in held.Deserialize<WatchlistGroup[]>(new JsonSerializerOptions(context.Json) { PropertyNameCaseInsensitive = true }) ?? [])
                groupIds.Add(group.Id);

        var workspace = context.Workspace;
        var events = new List<EventForEventSourceId>();
        var addValidator = new AddWatchlistItemValidator();
        var thresholdValidator = new SetWatchlistAlertThresholdValidator();
        var seen = new HashSet<Guid>();
        foreach (var entry in entries)
        {
            if (entry is not { MarketKey: { Length: > 0 and <= WorkspaceImportLimits.MaxMarketKeyLength } market } || !IsCanonicalScope(market) || entry.AddedAt == default)
                return Refused($"A watchlist entry {Invalid}");
            var key = new MarketKey(market);
            var add = new AddWatchlistItem(workspace, key, entry.ItemId);
            if (!addValidator.Validate(add).IsValid) return Refused($"A watchlist entry {Invalid}");
            var id = WatchlistEntryId.For(workspace, key, entry.ItemId);
            // The same item twice in one market would leave whichever band came last.
            if (!seen.Add(id.Value)) return Refused($"A watchlist entry {Invalid}");
            events.AddRange(add.Handle(null).Select(added => At(new(id, added), entry.AddedAt)));
            if (entry.Organization is { } organization)
            {
                if (!organization.IsValid || organization.GroupIds.Any(group => !groupIds.Contains(group)))
                    return Refused($"A watchlist entry {Invalid} Include the matching watchlist groups and valid tags.");
                events.Add(At(new(id, new WatchlistItemOrganized(workspace, key, entry.ItemId, organization.Canonical())), entry.AddedAt));
            }

            if (entry.AlertBelowCopper is null && entry.AlertAboveCopper is null) continue;
            var threshold = new SetWatchlistAlertThreshold(workspace, key, entry.ItemId, entry.AlertBelowCopper, entry.AlertAboveCopper);
            var watched = new WatchlistEntry(id, workspace, key, entry.ItemId, null, null, entry.AddedAt);
            if (!thresholdValidator.Validate(threshold).IsValid || !threshold.Handle(watched).TryGetResult(out var recorded))
                return Refused($"A watchlist entry {Invalid}");
            events.Add(At(new(id, recorded), entry.AddedAt));
        }

        return new(events, 0, string.Empty) { Summaries = entries.Length > 0 ? [new(Name, entries.Length, 0)] : [] };
    }

    // The group snapshot and the entry checks are admitted centrally (Merging.cs, watchlist admission 50).
    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    // Entered text keeps the time it was entered, as the read models show it.
    static EventForEventSourceId At(EventForEventSourceId @event, DateTimeOffset occurred) =>
        new(@event.EventSourceId, @event.Event) { Occurred = occurred };

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // The file's reader binds names without regard to case.
    static WatchlistEntryBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<WatchlistEntryBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });

    // The scope key Forever Atlas writes: region/ruleset/house, each part non-empty, lower case and without spaces,
    // as MarketKey.For makes it. Local price data is not needed: the key names a scope, it does not prove one.
    static bool IsCanonicalScope(string key) =>
        key.Split('/') is { Length: 3 } parts && parts.All(part => part.Length > 0 && part == MarketKey.For(part, part, part).Value.Split('/')[0] &&
            !part.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)));
}
