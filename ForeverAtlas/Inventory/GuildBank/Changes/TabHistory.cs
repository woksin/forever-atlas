using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.GuildBank.Changes;

/// <summary>Recent tab readings on the character stream that observed them.</summary>
[ReadModel]
public record GuildBankTabHistory
{
    public required CharacterId Id { get; init; }

    public required WorkspaceId WorkspaceId { get; init; }

    public required GuildBankTabReadings[] Tabs { get; init; }

    public static GuildBankTabHistory Reduce(GuildBankTabsObserved observed, GuildBankTabHistory? current, EventContext context)
    {
        var added = observed.Reading.Tabs.Select(tab => new GuildBankTabReadings(observed.Reading.GuildName, tab.TabIndex, [tab]));
        return new()
        {
            Id = new(Guid.Parse(context.EventSourceId.Value)),
            WorkspaceId = observed.WorkspaceId,
            Tabs = KeepLatest((current?.Tabs ?? []).Concat(added))
        };
    }

    public static GuildBankTabHistory? Reduce(CharacterRemovedWithWorkspace removed, GuildBankTabHistory? current) => null;

    static GuildBankTabReadings[] KeepLatest(IEnumerable<GuildBankTabReadings> tabs) =>
        [.. tabs.GroupBy(tab => (tab.GuildName, tab.TabIndex)).Select(group => new GuildBankTabReadings(
            group.Key.GuildName,
            group.Key.TabIndex,
            [.. group.SelectMany(tab => tab.Readings)
                .DistinctBy(reading => reading.ObservedAt)
                .OrderByDescending(reading => reading.ObservedAt)
                .Take(20)]))];
}

public record GuildBankTabReadings(string GuildName, int TabIndex, GuildBankTab[] Readings);
