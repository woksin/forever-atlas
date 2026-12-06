using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Agenda.PlayWindows;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Leveling.Demo;

public sealed class LevelingTargetsSeed : IDemoSeed
{
    public IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, DateTimeOffset now)
    {
        var ember = CharacterId.For(workspace, Alias, Ember);
        var quill = CharacterId.For(workspace, Alias, "demo-quill");
        var aster = CharacterId.For(workspace, Alias, Aster);
        var date = new TargetDate(DateOnly.FromDateTime(now.UtcDateTime.AddDays(14)));
        yield return new(workspace, new LevelingQueueOrderSet([ember, quill, aster]));
        yield return new(ember, new LevelingTargetSet(workspace, new(26), date));
        yield return new(quill, new LevelingTargetSet(workspace, new(15), date));
        yield return new(aster, new LevelingTargetSet(workspace, new(40), date));
        yield return new(workspace, new PlayWindowsSet([new(2, 18 * 60, 120), new(4, 18 * 60, 120), new(6, 14 * 60, 240)]));
    }
}
