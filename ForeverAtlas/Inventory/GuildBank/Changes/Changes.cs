using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.GuildBank.Changes;

/// <summary>Net count changes between recorded tab readings, not a log of actions.</summary>
[ReadModel]
public record GuildBankTabChanges
{
    public required WorkspaceId WorkspaceId { get; init; }

    public required CharacterId CharacterId { get; init; }

    public required string GuildName { get; init; }

    public required int TabIndex { get; init; }

    public required string TabName { get; init; }

    public required GuildBankChangeReading[] Readings { get; init; }

    public static ISubject<IEnumerable<GuildBankTabChanges>> GuildBankChangesInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        (workspaceId is null || workspaceId == WorkspaceId.NotSet
            ? Observable.Return<IEnumerable<GuildBankTabChanges>>([])
            : models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted)
                .CombineLatest(models.Observe<GuildBankTabHistory>(row => row.WorkspaceId == workspaceId),
                    (workspaces, histories) => GuildBankChangeTimeline.For(workspaces.SingleOrDefault(), histories)))
            .AsLiveQuery();
}

static class GuildBankChangeTimeline
{
    internal static IEnumerable<GuildBankTabChanges> For(WorkspaceContents? workspace, IEnumerable<GuildBankTabHistory> histories)
    {
        if (workspace is null) return [];
        var ids = workspace.CharacterIds.ToHashSet();
        // A guild name is only a label; the observing character is part of the tab's identity.
        return histories.Where(history => ids.Contains(history.Id.Value)).SelectMany(history =>
            history.Tabs.Select(tab => new GuildBankTabChanges
            {
                WorkspaceId = workspace.Id,
                CharacterId = history.Id,
                GuildName = tab.GuildName,
                TabIndex = tab.TabIndex,
                TabName = tab.Readings[0].Name,
                Readings = Timeline(tab.Readings)
            }));
    }

    static GuildBankChangeReading[] Timeline(GuildBankTab[] newestFirst) =>
        [.. newestFirst.Zip(newestFirst.Skip(1), (newer, older) => new GuildBankChangeReading(newer.ObservedAt, older.ObservedAt, Diff(older, newer))),
            new(newestFirst[^1].ObservedAt, null, [])];

    internal static GuildBankItemChange[] Diff(GuildBankTab older, GuildBankTab newer)
    {
        var before = Counts(older);
        var after = Counts(newer);
        return [.. before.Keys.Union(after.Keys).Order()
            .Select(id => new GuildBankItemChange(id, after.GetValueOrDefault(id) - before.GetValueOrDefault(id)))
            .Where(change => change.Delta != 0)];
    }

    static Dictionary<int, long> Counts(GuildBankTab reading) =>
        reading.Stacks.GroupBy(stack => stack.ItemId).ToDictionary(group => group.Key, group => group.Sum(stack => (long)stack.Quantity));
}

public record GuildBankChangeReading(DateTimeOffset At, DateTimeOffset? ComparedWith, GuildBankItemChange[] Changes);

public record GuildBankItemChange(int ItemId, long Delta);
