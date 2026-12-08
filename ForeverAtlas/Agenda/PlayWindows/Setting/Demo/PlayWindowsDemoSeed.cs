using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Agenda.PlayWindows.Setting.Demo;

/// <summary>The demo's weekly play windows.</summary>
public sealed class PlayWindowsDemoSeed : IDemoSeed
{
    public int Position => 1010;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        yield return new(context.Workspace, new PlayWindowsSet([new(2, 18 * 60, 120), new(4, 18 * 60, 120), new(6, 14 * 60, 240)]));
    }
}
