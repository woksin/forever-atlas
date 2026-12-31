using System.Text;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.Council.Board;
using ForeverAtlas.Groups.LootProfile;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Progression.Gear.Targets;
using ForeverAtlas.Workspaces;
using Profile = ForeverAtlas.Groups.LootProfile.LootProfile;

namespace ForeverAtlas.Specs.Groups.Council.for_CouncilBoard;

public class when_reading_received_profiles : Specification
{
    [Fact]
    public void should_report_age_equipped_rank_and_replacements_and_flag_expiry_until_the_retention_deadline()
    {
        var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var candidate = new GroupMemberId(Guid.NewGuid());
        var pastRetention = new GroupMemberId(Guid.NewGuid());
        var file = Encoding.UTF8.GetString(new Profile
        {
            Targets = [new(1, 10, 3, GearTargetHorizon.Stopgap), new(1, 11, 5, null), new(1, 12, 1, GearTargetHorizon.Final)],
            Equipped = new(now.AddDays(-7), 5, [new(1, 11)]),
            UpgradeDeltas = new(null, "Raider's method", [], [new(1, 10, 0m)]),
        }.ToJson());
        var members = new GroupMemberRow[] { new(candidate, "Candidate", 0), new(pastRetention, "Old member", 0) };
        var profiles = new StoredProfile[]
        {
            new(candidate, now.AddDays(-40).ToUnixTimeSeconds(), new(2026, 11, 1), false, file),
            new(pastRetention, now.AddDays(-40).ToUnixTimeSeconds(), new(2026, 10, 31), true, file),
        };

        var board = CouncilBoardView.For(10, Guid.Empty, members, profiles, null, [], now);

        var row = board.Candidates.Single();
        row.Status.Expired.ShouldBeTrue();
        row.Status.ProfileAgeDays.ShouldEqual(40);
        row.Delta.ShouldEqual(0m);
        row.DeltaMethod.ShouldEqual("Raider's method");
        row.Equipped.ShouldEqual(new CouncilItem(11, 5, false));
        row.EquipmentAgeDays.ShouldEqual(7);
        row.ReplacedSoonBy.Single().ShouldEqual(new CouncilItem(12, 1, false));
        board.Profiles.Single().MemberId.ShouldEqual(candidate);
    }

    [Fact]
    public void should_call_an_item_not_listed_only_when_the_shared_target_list_lacks_it()
    {
        Candidate([new(1, 10, null, null)]).ShouldEqual((null, false, new CouncilItem(11, null, true)));
        Candidate(null).ShouldEqual((null, false, new CouncilItem(11, null, false)));
        Candidate([new(1, 11, null, null)]).ShouldEqual((null, true, new CouncilItem(11, null, false)));
    }

    [Fact]
    public void should_show_where_a_candidate_stepped_aside_in_the_last_twelve_weeks()
    {
        var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var member = new GroupMemberId(Guid.NewGuid());
        var file = Encoding.UTF8.GetString(new Profile { Targets = [new(1, 10, null, null)] }.ToJson());
        LootDecision Award(int item, int daysAgo) => new(new(Guid.NewGuid()), null, new(Guid.NewGuid()), Guid.NewGuid(),
            new(item, now.AddDays(-daysAgo), [], new(Guid.NewGuid()), LootClause.MainSpec, false));
        LootDecision[] awards = [Award(20, 83), Award(21, 84), Award(22, 1), Award(23, 1)];
        var book = new LootRulesBook(WorkspaceId.New(), [], awards) { Yields = [.. awards[..3].Select(award => new LootYield(award.Id, member))] };

        var row = CouncilBoardView.For(10, Guid.Empty, [new(member, "Candidate", 0)],
            [new(member, now.ToUnixTimeSeconds(), new(2026, 12, 14), false, file)], book, [1], now).Candidates.Single();

        row.SteppedAside.ShouldEqual([new(22, 1), new(20, 83)]);
    }

    static (int? Rank, bool NotListed, CouncilItem? Equipped) Candidate(LootProfileTarget[]? targets)
    {
        var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var member = new GroupMemberId(Guid.NewGuid());
        var file = Encoding.UTF8.GetString(new Profile { Targets = targets, Equipped = new(now, 0, [new(1, 11)]) }.ToJson());
        var row = CouncilBoardView.For(10, Guid.Empty, [new(member, "Candidate", 0)],
            [new(member, now.ToUnixTimeSeconds(), new(2026, 12, 14), false, file)], null, [1], now).Candidates.Single();
        return (row.Rank, row.NotListed, row.Equipped);
    }
}
