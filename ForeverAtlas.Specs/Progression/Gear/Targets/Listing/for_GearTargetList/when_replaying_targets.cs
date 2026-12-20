using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Targets.Clearing;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.Targets.Ranking;
using ForeverAtlas.Progression.Gear.Targets.Setting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Gear.Targets.Listing.for_GearTargetList;

public class when_replaying_targets
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task should_insert_at_the_chosen_rank_and_close_the_gap_when_removed(bool removeRank, bool clearTarget)
    {
        var other = CharacterId.New();
        object[] facts = [
            new GearTargetSet(_character, 1, 100), new GearTargetSet(_character, 1, 200), new GearTargetSet(_character, 1, 300),
            new GearTargetSet(_character, 2, 200), new GearTargetSet(other, 1, 200),
            new GearTargetRanked(_character, 2, 200, 1), new GearTargetRanked(other, 1, 200, 1),
            new GearTargetRanked(_character, 1, 100, 1), new GearTargetRanked(_character, 1, 200, 1),
            // Setting an existing target again must not drop its rank or create a duplicate.
            new GearTargetSet(_character, 1, 200)
        ];
        if (removeRank) facts = [.. facts, clearTarget ? new GearTargetCleared(_character, 1, 200) : new GearTargetUnranked(_character, 1, 200)];

        var list = await GearTargetReplay.From(_workspace, facts);

        var expected = new List<(CharacterId Character, int Slot, int Item, int? Rank)>
        {
            (_character, 1, 100, removeRank ? 1 : 2), (_character, 1, 300, null), (_character, 2, 200, 1), (other, 1, 200, 1)
        };
        if (!clearTarget) expected.Add((_character, 1, 200, removeRank ? null : 1));
        list.Targets.Select(target => (target.CharacterId, target.Slot, target.ItemId, target.Rank)).ShouldContainOnly([.. expected]);
    }

    [Fact]
    public async Task should_keep_legacy_targets_without_rank_horizon_or_citation()
    {
        var list = await GearTargetReplay.From(_workspace, new GearTargetSet(_character, 1, 100), new GearTargetSet(_character, 1, 200),
            new GearTargetCleared(_character, 1, 100));

        list.Targets.ShouldContainOnly(new GearTarget(_character, 1, 200));
    }
}
