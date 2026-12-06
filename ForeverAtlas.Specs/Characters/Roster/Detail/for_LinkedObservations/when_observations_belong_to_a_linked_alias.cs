using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Characters.Roster.Detail.for_LinkedObservations;

public class when_observations_belong_to_a_linked_alias
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_show_a_newer_balance_and_ledger_origin_only_while_linked(bool linked)
    {
        var workspace = WorkspaceId.New();
        var observed = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
        var kept = Character(workspace, "Kept", observed, 3);
        var alias = Character(workspace, "Alias", observed.AddHours(1), 7) with
        {
            LinkedInto = linked ? kept.Id : null,
            RetiredAt = linked ? observed : null
        };
        var cash = new LedgerEntry(new(Guid.NewGuid()), workspace, alias.Id, CashDirection.Income, LedgerCategory.QuestReward, new(4), observed, null);

        var roster = LinkedObservations.Active([kept, alias]);
        var line = LedgerMath.Build(workspace, [cash], [], aliases: [alias]).Lines.Single();

        roster.Length.ShouldEqual(linked ? 1 : 2);
        roster.Single(row => row.Id == kept.Id).Currency!.Copper!.Value.ShouldEqual(linked ? 7L : 3L);
        line.CharacterId.ShouldEqual(linked ? kept.Id : alias.Id);
        line.AliasOrigin.ShouldEqual(linked ? alias.Name.Value : null);
        cash.CharacterId.ShouldEqual(alias.Id);
    }

    static CharacterDetail Character(WorkspaceId workspace, string name, DateTimeOffset at, long gold) =>
        new(new(Guid.NewGuid()), workspace, new(name), null, null, null, null, GameRegion.Unknown, GameRuleset.Unknown, at, false, [],
            Currency: new(SectionCompleteness.Complete, at, new(gold)));
}
