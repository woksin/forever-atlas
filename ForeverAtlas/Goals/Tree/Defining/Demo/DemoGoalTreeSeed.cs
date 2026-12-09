using ForeverAtlas.Accounts.Import.Demo;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Goals.Tree.Defining.Demo;

/// <summary>The demo's sample expedition goal with its four child goals.</summary>
public sealed class DemoGoalTreeSeed : IDemoSeed
{
    public int Position => 300;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context)
    {
        var tailor = context.Character(Aster);
        AccountGoalId expedition = context.IdFor("goal", "expedition");
        AccountGoalId level = context.IdFor("goal", "level");
        AccountGoalId fieldMap = context.IdFor("goal", "field-map");
        AccountGoalId packKit = context.IdFor("goal", "pack-kit");
        AccountGoalId deliverKit = context.IdFor("goal", "deliver-kit");
        var workspace = context.Workspace;
        return Task.FromResult<IEnumerable<EventForEventSourceId>>(
        [
            new(workspace, new AccountGoalDefined(expedition, "Sample archive expedition", GoalTarget.Manual, [], null, null, [])),
            new(workspace, new AccountGoalDefined(level, "Sample: reach level 35", new(GoalMeasure.Level, Amount: 35),
                [tailor], null, expedition, [])),
            new(workspace, new AccountGoalDefined(fieldMap, "Sample: review the field map", GoalTarget.Manual, [], null, expedition, [])),
            new(workspace, new AccountGoalDefined(packKit, "Sample: pack the field kit", GoalTarget.Manual, [], null, expedition, [])),
            new(workspace, new AccountGoalDefined(deliverKit, "Sample: deliver the field kit", GoalTarget.Manual, [], context.Now.AddDays(7),
                expedition, [packKit]))
        ]);
    }
}
