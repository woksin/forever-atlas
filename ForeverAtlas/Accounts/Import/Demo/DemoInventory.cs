using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.Reservations;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoInventory
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, DateTimeOffset now)
    {
        var tailor = CharacterId.For(workspace, Alias, Aster);
        yield return new(MailRoutingRuleId.New(), new MailRoutingRuleDefined(workspace, "Sample cloth to the tailor",
            MailRoutingMatch.ItemList, [SilkCloth, MageweaveCloth], null, tailor, 0, 0));
        yield return new(ItemReserveId.For(workspace, MageweaveCloth), new ItemReserveSet(workspace, MageweaveCloth, 5, "Sample tailoring stock"));
        yield return new(RestockProfileId.For(workspace, tailor), new RestockProfileSaved(workspace, tailor,
            [new(SilkCloth, "Silk Cloth", 60, "Sample workshop supplies"), new(BoltOfMageweave, "Bolt of Mageweave", 2, null)]));
        yield return new(tailor, new GearSetsObserved(workspace, GearSetAddon.ItemRack, now.AddHours(-2),
            [new("Sample expedition set", [new(5, Vest), new(16, 9951003), new(17, null)])]));
    }
}
