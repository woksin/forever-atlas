using System.Text;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.Council.Wanted;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Progression.Gear.Targets;
using Profile = ForeverAtlas.Groups.LootProfile.LootProfile;

namespace ForeverAtlas.Specs.Groups.Council.for_CouncilWantedItems;

public class when_listing_what_members_want : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly DateOnly _today = new(2026, 12, 1);
    static readonly GroupMemberRow _first = new(new GroupMemberId(Guid.NewGuid()), "Aina", 0);
    static readonly GroupMemberRow _second = new(new GroupMemberId(Guid.NewGuid()), "Brannoc", 0);

    [Fact]
    public void should_separate_items_wanted_by_several_from_those_wanted_by_one()
    {
        var view = View(
            Received(_first, new Profile
            {
                Targets = [new(1, 30, 9, null), new(2, 20, 5, null), new(3, 10, 1, null)],
                UpgradeDeltas = new(null, "Scale", [], [new(1, 30, 1m)]),
            }),
            Received(_second, new Profile
            {
                Targets = [new(1, 30, 1, null), new(2, 40, 1, null)],
                UpgradeDeltas = new(null, "Scale", [], [new(1, 30, 99m)]),
            }));

        view.Shared.Select(item => item.ItemId).ShouldEqual(new[] { 30 });
        view.Shared.Single().Members.Select(member => member.Label).ShouldEqual(new[] { "Aina", "Brannoc" });
        view.Single.Select(item => item.ItemId).ShouldEqual(new[] { 10, 20, 40 });
        view.SharedCount.ShouldEqual(1);
        view.SingleCount.ShouldEqual(3);
    }

    [Fact]
    public void should_leave_out_expired_profiles()
    {
        var view = View(
            Received(_first, new Profile { Targets = [new(1, 10, null, null)] }, _today),
            Received(_second, new Profile { Targets = [new(1, 10, null, null)] }, _today.AddDays(-1)));

        view.ProfileCount.ShouldEqual(1);
        view.Single.Single().Members.Single().MemberId.ShouldEqual(_first.Id);
    }

    [Fact]
    public void should_count_a_member_once_and_report_the_slot_they_rank_highest()
    {
        var view = View(Received(_first, new Profile
        {
            Targets = [new(11, 10, 4, GearTargetHorizon.Stopgap), new(12, 10, 2, GearTargetHorizon.Final)],
            UpgradeDeltas = new("Raid weights", "Scale", [], [new(11, 10, 30m), new(12, 10, 12m)]),
        }));

        var want = view.Single.Single().Members.Single();
        want.Rank.ShouldEqual(2);
        want.Horizon.ShouldEqual(GearTargetHorizon.Final);
        want.Delta.ShouldEqual(12m);
        want.ScaleName.ShouldEqual("Raid weights");
        want.OtherSlotToo.ShouldBeTrue();
    }

    [Fact]
    public void should_keep_missing_values_unknown()
    {
        var view = View(Received(_first, new Profile
        {
            Targets = [new(1, 10, null, null)],
            UpgradeDeltas = new("Raid weights", "Scale", [], [new(2, 20, 0m)]),
        }));

        var unknown = view.Single.Single(item => item.ItemId == 10).Members.Single();
        unknown.Rank.ShouldBeNull();
        unknown.Horizon.ShouldBeNull();
        unknown.Delta.ShouldBeNull();
        unknown.ScaleName.ShouldBeNull();
        view.Single.Single(item => item.ItemId == 20).Members.Single().Delta.ShouldEqual(0m);
    }

    [Fact]
    public void should_leave_out_worn_items_but_keep_a_second_wanted_copy()
    {
        var view = View(Received(_first, new Profile
        {
            Targets = [new(11, 10, null, null), new(13, 20, 1, null), new(14, 20, 2, null)],
            UpgradeDeltas = new(null, "Scale", [], [new(13, 20, 0m), new(14, 20, 14m)]),
            Equipped = new(null, null, [new(12, 10), new(13, 20)]),
        }));

        var item = view.Single.Single();
        item.ItemId.ShouldEqual(20);
        var want = item.Members.Single();
        want.WearsOne.ShouldBeTrue();
        want.Rank.ShouldEqual(2);
        want.Delta.ShouldEqual(14m);
    }

    [Fact]
    public void should_show_a_recorded_win_without_removing_the_item()
    {
        var winner = _second.Id;
        var book = new LootRulesBook(default!, [], [Won(_now.AddDays(-40)), Won(_now.AddHours(1))]);

        var view = CouncilWantedView.For([_first, _second],
            [
                Received(_first, new Profile { Targets = [new(1, 10, null, null)], Wins = new(4, [new(10, null, _today.AddDays(-3), null, "lootChat")]) }),
                Received(_second, new Profile { Targets = [new(1, 10, null, null)] }),
            ], book, _now);

        view.Shared.Single().Members.Select(member => member.WonDaysAgo).ShouldEqual(new int?[] { 3, 40 });

        LootDecision Won(DateTimeOffset at) => new(default!, null, default!, Guid.NewGuid(),
            new LootAward(10, at, [winner], winner, LootClause.BestInSlot, false), default, default);
    }

    static CouncilWantedItems View(params StoredProfile[] profiles) => CouncilWantedView.For([_first, _second], profiles, null, _now);

    static StoredProfile Received(GroupMemberRow member, Profile profile, DateOnly? validUntil = null) =>
        new(member.Id, _now.ToUnixTimeSeconds(), validUntil ?? _today.AddDays(7), false, Encoding.UTF8.GetString(profile.ToJson()));
}
