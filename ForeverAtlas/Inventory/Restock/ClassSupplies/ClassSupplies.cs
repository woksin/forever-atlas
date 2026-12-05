using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Restock.Shortfall;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Restock.ClassSupplies;

public record UtilitySupply(int ItemId, string Kind, string? Name, int? SuggestedTarget, long? Bags, long? Bank);

[ReadModel]
public record ClassSupplyStock(WorkspaceId WorkspaceId, CharacterId CharacterId, RestockSection Bags, RestockSection Bank, UtilitySupply[] Rows)
{
    public static async Task<ClassSupplyStock?> ClassSuppliesForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models,
        TimeProvider clock, CancellationToken cancellationToken)
    {
        if (workspaceId is null || characterId is null ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace ||
            await CharacterDetail.CharacterById(workspaceId, characterId, models) is not { LinkedInto: null } character || character.IsDemo != workspace.IsDemo)
            return null;

        var now = clock.GetUtcNow();
        var bags = RestockShortfalls.Counted.From(InventoryLocation.Bags, character.Bags, now);
        var bank = RestockShortfalls.Counted.From(InventoryLocation.Bank, character.Bank, now);
        var ids = bags.Counts.Keys.Concat(bank.Counts.Keys).ToHashSet();
        var lookup = ids.Concat(SupplyKinds.All.Select(kind => kind.DefaultId)).Distinct().ToArray();
        var catalog = await models.Current<ItemInfo>(row => row.WorkspaceId == workspaceId && lookup.Contains(row.Observation.ItemId))
            .WaitAsync(cancellationToken);
        var items = catalog.Select(row => row.Observation).DistinctBy(item => item.ItemId).ToDictionary(item => item.ItemId);

        return new(workspaceId, characterId, bags.Section, bank.Section, [.. SupplyKinds.All.SelectMany(kind =>
        {
            var observed = ids.Where(id => kind.Matches(id, items.GetValueOrDefault(id))).Order().ToArray();
            var suggested = character.Class is { } className && kind.Classes.Contains(className.Trim(), StringComparer.OrdinalIgnoreCase);
            var candidates = observed.Length == 0 && suggested ? new[] { kind.DefaultId } : observed;
            return candidates.Select(id =>
                new UtilitySupply(id, kind.Name, items.GetValueOrDefault(id)?.Name, suggested ? kind.Target : null, bags.Of(id), bank.Of(id)));
        })]);
    }
}

static class SupplyKinds
{
    internal static readonly Kind[] All =
    [
        new("shard", 6265, 10, ["WARLOCK"], [6265]),
        new("healthstone", 5512, 1, ["WARLOCK"], [5512, 19004, 19005, 5511, 19006, 19007, 5509, 19008, 19009, 5510, 19010, 19011, 9421, 19012, 19013]),
        new("food", 5349, 20, ["MAGE"], [5349, 1113, 1114, 1487, 8075, 8076, 22895]),
        new("water", 5350, 20, ["MAGE"], [5350, 2288, 2136, 3772, 8077, 8078, 8079]),
        new("arrows", 2512, 200, ["HUNTER", "ROGUE", "WARRIOR"], [2512, 2515, 3030, 11285, 18042, 19316, 12654], 2),
        new("bullets", 2516, 200, ["HUNTER", "ROGUE", "WARRIOR"], [2516, 2519, 3033, 11284, 15997, 19317, 10512, 10513], 3)
    ];

    internal sealed record Kind(string Name, int DefaultId, int Target, string[] Classes, int[] Ids, int? AmmoSubclass = null)
    {
        internal bool Matches(int id, ItemInfoObservation? item) =>
            Ids.Contains(id) || (AmmoSubclass is not null && item is { ClassId: 6 } && item.SubclassId == AmmoSubclass);
    }
}
