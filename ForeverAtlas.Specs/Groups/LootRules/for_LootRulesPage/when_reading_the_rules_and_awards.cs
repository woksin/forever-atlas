using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.LootRules.Decisions.Voiding;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.LootRules.for_LootRulesPage;

public class when_reading_the_rules_and_awards : Specification
{
    [Theory]
    [InlineData(LootReset.Weekly, 2)]
    [InlineData(LootReset.PerRaid, 2)]
    public void should_count_recent_wins_and_reset_the_counter_without_voided_awards(LootReset reset, int plusOne)
    {
        var workspace = WorkspaceId.New();
        var winner = new GroupMemberId(Guid.NewGuid());
        var raid = new LootRaidId(Guid.NewGuid());
        var otherRaid = new LootRaidId(Guid.NewGuid());
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero); // Wednesday
        var version = new LootRulesVersion(new(Guid.NewGuid()), now.AddDays(-60), null, [winner],
            new(LootTemplate.MainSpecPlusOne, [], reset, 0, false, UnreservedLoot.None, []));
        LootDecision Award(LootRaidId id, int daysAgo) => new(new(Guid.NewGuid()), version.Id, id, Guid.NewGuid(),
            new(19019, now.AddDays(-daysAgo), [winner], winner, LootClause.MainSpec, false));
        var voided = Award(raid, 0);
        var book = new LootRulesBook(workspace, [version], [voided, Award(raid, 1), Award(otherRaid, 2), Award(otherRaid, 4), Award(raid, 28)]);
        var current = LootRulesBook.Reduce(new LootDecisionVoided(workspace, voided.Id), book);

        var page = LootRulesPage.View(current, [], new Dictionary<Guid, PrivateLootNote>(), raid, now);

        Assert.Single(page.Wins).ShouldEqual(new LootWinRow(winner, GroupMembersStore.ForgottenLabel, 3, plusOne));
        Assert.DoesNotContain(page.Awards, row => row.Decision.Id == voided.Id);
    }
}
