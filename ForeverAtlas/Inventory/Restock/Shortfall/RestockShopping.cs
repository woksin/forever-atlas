using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;

namespace ForeverAtlas.Inventory.Restock.Shortfall;

/// <summary>One known restock shortfall, as a row the existing shopping list can carry.</summary>
internal sealed record RestockShoppingLine(int ItemId, string Name, long Quantity);

internal static class RestockShopping
{
    /// <summary>
    /// The shopper's known shortfalls. A target whose shortfall is unknown (bags or bank not completely observed) adds
    /// nothing: the list never asks to buy a guessed quantity. Names come from the observed item catalog when it has
    /// the item, otherwise they are the ones the player entered.
    /// </summary>
    internal static async Task<IReadOnlyList<RestockShoppingLine>> For(IReadModels models, CharacterDetail shopper, DateTimeOffset now)
    {
        var workspaceId = shopper.WorkspaceId;
        var profile = (await models.Current<RestockProfile>(candidate => candidate.WorkspaceId == workspaceId))
            .FirstOrDefault(candidate => candidate.CharacterId == shopper.Id);
        profile = EffectiveRestock.ForCharacter(await RestockTemplateBook.Load(workspaceId, models), shopper, profile);
        if (profile is not { Items.Length: > 0 }) return [];

        // Workshop exports have no group confirmation control; do not add an unconfirmed substitute.
        var groups = new GroupTargets((await models.GetInstanceById<ConsumableGroupBook>(workspaceId.Value))?.Groups ?? []);
        var names = (await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId))
            .GroupBy(item => item.Observation.ItemId).ToDictionary(group => group.Key, group => group.First().Observation.Name);
        return [.. RestockShortfalls.Compare(profile, shopper, now).Lines
            .Where(line => line.Shortfall is > 0 && !groups.Includes(line.ItemId))
            .Select(line => new RestockShoppingLine(line.ItemId, NameOf(line, names), line.Shortfall!.Value))];
    }

    static string NameOf(RestockLine line, Dictionary<int, string> names)
    {
        var name = AddonExportScope.Clean(names.GetValueOrDefault(line.ItemId) ?? line.ItemName);
        return name.Length == 0 ? $"Item #{line.ItemId}" : name;
    }
}
