using System.Text.Json;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Today.Sessions.LinkingFarmSession;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_explaining_a_loot_scorecard_row : given.two_workspaces
{
    const int Item = 81501;
    FigureExplanation _row = null!;

    void Establish()
    {
        Rows(new WorkspaceContents(_granted, false, [_ownCharacter.Value], []),
            new WorkspaceContents(_foreign, false, [_foreignCharacter.Value], []));
        Rows<SavedRecommendation>();
        Rows<SavedFarmSessionLink>();
        Rows(Session(_granted, 60), Session(_foreign, 1000));
    }

    async Task Because() => _row = await Call(tools => tools.ExplainFigure("scorecard:loot:2026-03-09:UTC", default));

    [Fact]
    public void should_compare_only_local_sales_against_the_saved_values()
    {
        _row.Knowledge.ShouldEqual(Knowledge.Known);
        var row = JsonSerializer.SerializeToElement(_row.Inputs, JsonSerializerOptions.Web).GetProperty("row");
        (row.GetProperty("sales").GetInt32(), row.GetProperty("estimatedCopper").GetInt64(), row.GetProperty("realizedCopper").GetInt64(),
            row.GetProperty("percent").GetInt32()).ShouldEqual((3, 300L, 180L, 60));
    }

    [Fact]
    public void should_date_the_estimate_and_recorded_outcome_separately() =>
        (_row.UntrustedSources[0].OldestObservedAt, _row.UntrustedSources[1].NewestObservedAt)
            .ShouldEqual(((DateTimeOffset?)_observedAt.AddHours(-1), (DateTimeOffset?)_observedAt.AddMinutes(2)));

    FarmSession Session(WorkspaceId workspace, long saleCopper)
    {
        var end = _observedAt.AddHours(-1);
        var cash = Enumerable.Range(0, 3).Select(minute => new FarmCashLine(FarmCashKind.Sale, new(saleCopper),
            _observedAt.AddMinutes(minute), ItemId: Item, Quantity: 1)).ToArray();
        return new(FarmSessionId.New(), workspace, _ownCharacter, null, FarmSessionSource.Manual, FarmSessionState.Ended,
            end.AddHours(-1), end, null, 0, [new(Item, "Loot", 3, 3)], cash, [], new(end, new("historical", end.AddDays(-2), [new(Item, null, new(100))])));
    }
}
