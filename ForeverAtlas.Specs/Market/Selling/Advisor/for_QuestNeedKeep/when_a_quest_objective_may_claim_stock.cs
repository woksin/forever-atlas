using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Selling.Advisor.for_QuestNeedKeep;

public class when_a_quest_objective_may_claim_stock : Specification
{
    [Theory]
    [InlineData(14 * 86400, 321, 3, true, false)]
    [InlineData(14 * 86400 + 1, 321, 3, false, false)]
    [InlineData(0, null, 3, false, false)]
    [InlineData(0, 321, null, true, true)]
    public void should_protect_whole_stacks_only_for_current_identified_needs(int ageSeconds, int? itemId, int? need,
        bool keepFirst, bool keepSecond)
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var holder = new CharacterDetail(CharacterId.New(), WorkspaceId.New(), "Juniper", "Mage", "Human", 35, "Alliance", "EU", "PvE", now, false, []);
        var questing = holder with
        {
            Id = CharacterId.New(), Name = "Aster",
            QuestItemNeeds = new(1, now.AddSeconds(-ageSeconds), [new(17, "Supplies", 1, "Gather cloth", itemId, null, need, false)]),
        };
        var holding = new Holding(holder.Id, holder.Name.Value, holder.Faction, 321, InventoryLocation.Bags, 10, 2,
            Knowledge.Known, SectionCompleteness.Complete, now);
        var snapshot = new AccountSnapshot([holder, questing], [], [holding], now);
        SellStack[] stacks = [new(holder, 321, 1, 5, holding, null, default, Bound: false), new(holder, 321, 2, 5, holding, null, default, Bound: false)];

        stacks.KeepQuestNeeds(snapshot).Select(stack => stack.Protection.IsProtected).ToArray().ShouldEqual([keepFirst, keepSecond]);
    }
}
