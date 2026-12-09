using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.GuildBank.Reference;

/// <summary>Latest viewed tabs per character and latest observed guild. Not part of the holdings read model.</summary>
[ReadModel]
public record CharacterGuildBank(CharacterId Id, WorkspaceId WorkspaceId, ExportedGuildBank Reading)
{
    public static ISubject<IEnumerable<CharacterGuildBank>> GuildBankInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<CharacterGuildBank>(row => row.WorkspaceId == workspaceId).AsLiveQuery();

    public static CharacterGuildBank Reduce(GuildBankTabsObserved observed, CharacterGuildBank? current, EventContext context)
    {
        var incoming = observed.Reading;
        if (current is null)
            return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, incoming);

        var previous = current.Reading;
        if (incoming.GuildName != previous.GuildName)
            return incoming.ObservedAt > previous.ObservedAt ? current with { Reading = incoming } : current;

        var tabs = previous.Tabs.Concat(incoming.Tabs).GroupBy(tab => tab.TabIndex)
            .Select(group => group.MaxBy(tab => tab.ObservedAt)!).OrderBy(tab => tab.TabIndex).ToArray();
        var latest = incoming.ObservedAt > previous.ObservedAt ? incoming : previous;
        return current with { Reading = latest with { Tabs = tabs } };
    }

    public static CharacterGuildBank? Reduce(WorkspaceItemRemoved removed, CharacterGuildBank? current) => null;
    public static CharacterGuildBank? Reduce(CharacterRemovedWithWorkspace removed, CharacterGuildBank? current) => null;
}
