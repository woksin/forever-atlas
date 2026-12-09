using ForeverAtlas.Accounts.Import.Demo;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Agenda.Reminders.Creating.Demo;

/// <summary>The demo's sample reminder for the tailor.</summary>
public sealed class ReminderDemoSeed : IDemoSeed
{
    public int Position => 200;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var tailor = context.Character(Aster);
        yield return new(new ReminderId(context.IdFor("reminder", "check-expedition-supplies")),
            new ReminderCreated(context.Workspace, tailor, "Sample: check expedition supplies", context.Now.AddMinutes(-15)));
    }
}
