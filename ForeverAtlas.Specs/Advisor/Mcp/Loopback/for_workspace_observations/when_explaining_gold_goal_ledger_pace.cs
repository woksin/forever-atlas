using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_explaining_gold_goal_ledger_pace : given.two_workspaces
{
    FigureExplanation _result = null!;

    void Establish()
    {
        Instance(_granted.Value, new WorkspaceContents(_granted, false, [_ownCharacter.Value], []));
        var goal = new GoldGoal(new(_ownGoal), "Goal", 2400, _ownCharacter, _observedAt.AddDays(7), 7, null, _observedAt);
        Rows(new GoldGoalBook(_granted, [goal], false));
        Rows(new CharacterDirectoryEntry(_ownCharacter, _granted, "Alpha", null, null, 42, null, GameRegion.Unknown,
            GameRuleset.Unknown, _observedAt, false, CurrencyCompleteness: SectionCompleteness.Complete, CurrencyCopper: new(1000), CurrencyObservedAt: _observedAt));
        // Even a foreign ledger row containing the local character ID must not contribute.
        Rows(Income(_granted, 1, 20), Income(_granted, 2, 700), Income(_granted, 3, 700), Income(_granted, 10, 700), Income(_foreign, 1, 70000));
    }

    async Task Because() => _result = await Call(tools => tools.ExplainFigure($"gold-goal-feasibility:{_ownGoal:D}:ledger-pace", default));

    [Fact]
    public void should_only_compare_required_gold_with_the_granted_workspaces_pace()
    {
        _result.Knowledge.ShouldEqual(Knowledge.Known);
        var inputs = JsonSerializer.SerializeToElement(_result.Inputs, JsonSerializerOptions.Web);
        var pace = inputs.GetProperty("ledgerPace");
        (inputs.GetProperty("goal").GetProperty("requiredCopperPerDay").GetInt64(),
            pace.GetProperty("lowCopperPerDay").GetInt64(), pace.GetProperty("highCopperPerDay").GetInt64()).ShouldEqual((200L, 202L, 202L));
    }

    LedgerEntry Income(WorkspaceId workspace, int daysAgo, long copper) => new(LedgerEntryId.New(), workspace, _ownCharacter,
        CashDirection.Income, LedgerCategory.RawGold, copper, _observedAt.AddDays(-daysAgo), null);
}
