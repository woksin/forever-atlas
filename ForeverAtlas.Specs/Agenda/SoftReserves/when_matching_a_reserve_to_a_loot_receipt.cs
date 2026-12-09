using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Agenda.SoftReserves;

public class when_matching_a_reserve_to_a_loot_receipt : Specification
{
    [Theory]
    [InlineData(true, 1, 100, true)]
    [InlineData(true, 0, 100, false)]
    [InlineData(true, -1, 100, false)]
    [InlineData(true, 168, 100, false)]
    [InlineData(true, 1, 101, false)]
    [InlineData(false, 1, 100, false)]
    public void should_only_mark_a_later_matching_receipt_from_the_same_character_and_week(
        bool sameCharacter, int hoursAfterMemo, int observedItem, bool seen)
    {
        var week = DateTimeOffset.UnixEpoch.AddDays(20_000);
        var owner = CharacterId.New();
        var receipt = week.AddHours(hoursAfterMemo);
        SoftReserveMemo memo = new(new(new(owner, week, "Raid", 100, null), week, null, null), week);
        var now = week.AddDays(8);
        var loot = new CharacterOwnLoot(sameCharacter ? owner : CharacterId.New(), WorkspaceId.New(), new(1, now, [new(observedItem, receipt)]));

        SoftReserveStatus.Evaluate([memo], owner, loot, now).Single().SeenInOwnLootAt.ShouldEqual(seen ? receipt : (DateTimeOffset?)null);
    }
}
