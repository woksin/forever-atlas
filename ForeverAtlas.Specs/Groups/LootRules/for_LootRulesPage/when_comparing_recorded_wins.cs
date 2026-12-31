using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Decisions.Yielding;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.LootRules.for_LootRulesPage;

public class when_comparing_recorded_wins : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly GroupMemberId _winner = new(Guid.NewGuid());
    static readonly GroupMemberId _other = new(Guid.NewGuid());
    static readonly GroupMemberRow[] _members = [new(_winner, "Brannoc", 0), new(_other, "Sella", 0)];

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(0, 1, 1)]
    [InlineData(-28 * 86400 + 1, 1, 1)]
    [InlineData(-28 * 86400, 0, 1)]
    [InlineData(-84 * 86400 + 1, 0, 1)]
    [InlineData(-84 * 86400, 0, 0)]
    public void should_count_an_award_only_inside_each_window(int secondsFromNow, int in4Weeks, int in12Weeks)
    {
        // The second member's award keeps the log from being empty when the first one is in the future.
        var row = Fairness(Award(_winner, secondsFromNow), Award(_other, -1))!.Members.Single(member => member.MemberId == _winner);

        (row.WinsIn4Weeks, row.WinsIn12Weeks, row.Clauses.Sum(clause => clause.Wins)).ShouldEqual((in4Weeks, in12Weeks, in12Weeks));
        (row.LastWin is null).ShouldEqual(secondsFromNow > 0);
    }

    [Fact]
    public void should_list_members_without_wins_first_and_summarize_forgotten_winners()
    {
        var fairness = Fairness(Award(_winner, -10), Award(new(Guid.NewGuid()), -20), Award(new(Guid.NewGuid()), -30, LootClause.Unspecified))!;

        fairness.Members.Select(row => row.Label).ToArray().ShouldEqual(["Sella", "Brannoc"]);
        fairness.Members[0].LastWin.ShouldBeNull();
        fairness.Forgotten!.WinsIn4Weeks.ShouldEqual(2);
        fairness.WithoutClause.ShouldEqual(1);
    }

    [Fact]
    public void should_not_count_a_voided_award()
    {
        var award = Award(_winner, -10);
        var book = LootRulesBook.Reduce(new LootDecisionVoided(_workspace, award.Id), new LootRulesBook(_workspace, [], [award]));

        View(book!).Fairness.ShouldBeNull();
    }

    [Theory]
    [InlineData(-84 * 86400 + 1, 1)]
    [InlineData(-84 * 86400, 0)]
    public void should_count_stepping_aside_inside_twelve_weeks_without_changing_the_order(int secondsFromNow, int count)
    {
        var award = Award(_winner, secondsFromNow);
        var before = new LootRulesBook(_workspace, [], [award]);
        var book = LootRulesBook.Reduce(new LootClaimYielded(_workspace, award.Id, new(Guid.NewGuid())),
            LootRulesBook.Reduce(new LootClaimYielded(_workspace, award.Id, _other), before))!;

        var fairness = View(book).Fairness!;

        fairness.Members.Select(row => row.MemberId).ShouldEqual(View(before).Fairness!.Members.Select(row => row.MemberId));
        fairness.Members.Single(row => row.MemberId == _other).SteppedAsideIn12Weeks.ShouldEqual(count);
        fairness.Members.Single(row => row.MemberId == _winner).SteppedAsideIn12Weeks.ShouldEqual(0);
        (fairness.Forgotten?.SteppedAsideIn12Weeks ?? 0).ShouldEqual(count);
    }

    static LootDecision Award(GroupMemberId winner, int secondsFromNow, LootClause clause = LootClause.MainSpec) =>
        new(new(Guid.NewGuid()), null, new(Guid.NewGuid()), Guid.NewGuid(), new(19019, _now.AddSeconds(secondsFromNow), [winner], winner, clause, false));

    static LootFairness? Fairness(params LootDecision[] awards) => View(new(_workspace, [], awards)).Fairness;

    static LootRulesPage View(LootRulesBook book) =>
        LootRulesPage.View(book, _members, new Dictionary<Guid, PrivateLootNote>(), new(Guid.Empty), _now);
}
