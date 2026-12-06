using ForeverAtlas.Agenda.PlayWindows;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoLevelingTargets
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, DateTimeOffset now)
    {
        var ember = CharacterId.For(workspace, Alias, Ember);
        var quill = CharacterId.For(workspace, Alias, "demo-quill");
        var aster = CharacterId.For(workspace, Alias, Aster);
        var date = now.AddDays(14).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        yield return new(workspace, new LevelingQueueOrderSet([ember, quill, aster]));
        yield return new(workspace, new LevelingTargetSet(workspace, new(ember, 26, date)));
        yield return new(workspace, new LevelingTargetSet(workspace, new(quill, 15, date)));
        yield return new(workspace, new LevelingTargetSet(workspace, new(aster, 40, date)));
        yield return new(workspace, new PlayWindowsSet([new(2, 18 * 60, 120), new(4, 18 * 60, 120), new(6, 14 * 60, 240)]));
    }
}
