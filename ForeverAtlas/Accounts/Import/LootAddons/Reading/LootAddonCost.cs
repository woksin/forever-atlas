using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import.LootAddons.Reading;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("loot-addon-cost-observed")]
public sealed record LootAddonCostObserved(string AdapterId, ExportedAddonCost Reading);

public sealed record LootAddonCost(string AdapterId, ExportedAddonCost Reading);

/// <summary>File size only, kept separate from the first-party addon memory/CPU measurements.</summary>
[ReadModel]
public sealed record LootAddonCosts(WorkspaceId Id, LootAddonCost[] Adapters)
{
    public static LootAddonCosts? Reduce(WorkspaceDeleted deleted, LootAddonCosts? current) => null;

    public static LootAddonCosts Reduce(LootAddonCostObserved observed, LootAddonCosts? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), [.. (current?.Adapters ?? []).Where(cost => cost.AdapterId != observed.AdapterId),
            new LootAddonCost(observed.AdapterId, observed.Reading)]);
}
