using ForeverAtlas.Accounts.Import.Demo;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Agenda.Timers.Setting.Demo;

/// <summary>The demo's sample supply-cache timer for the tailor.</summary>
public sealed class TimerDemoSeed : IDemoSeed
{
    public int Position => 210;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var tailor = context.Character(Aster);
        const string timer = "Sample supply cache";
        yield return new(TimerId.For(context.Workspace, tailor, TimerKind.Other, timer),
            new CharacterTimerSet(context.Workspace, tailor, TimerKind.Other, timer, null, context.Now.AddMinutes(-5), TimerSource.Manual));
    }
}
