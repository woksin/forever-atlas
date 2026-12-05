using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Agenda.Instances.Capping;
using ForeverAtlas.Agenda.Instances.Logging;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Goals.Gold.Setting;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Planning;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoActivities
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, DateTimeOffset now)
    {
        var tailor = CharacterId.For(workspace, Alias, Aster);
        var courier = CharacterId.For(workspace, Alias, Ember);
        const string timer = "Sample supply cache";
        yield return new(ReminderId.New(), new ReminderCreated(workspace, tailor, "Sample: check expedition supplies", now.AddMinutes(-15)));
        yield return new(TimerId.For(workspace, tailor, TimerKind.Other, timer),
            new CharacterTimerSet(workspace, tailor, TimerKind.Other, timer, null, now.AddMinutes(-5), TimerSource.Manual));
        yield return new(RaidPlanId.New(), new RaidPlanCreated(workspace, "fx-vault", "Fixture Vault", now.AddDays(2), "UTC",
            [tailor, courier], FixtureCatalog.Build, FixtureCatalog.Version.Version));

        var tracker = InstanceTrackerId.For(workspace);
        yield return new(tracker, new InstanceEntryCapSet(workspace, 3));
        foreach (var minutesAgo in new[] { 32, 19, 6 })
        {
            yield return new(tracker, new InstanceEntryLogged(workspace, tailor, DemoObservations.Instance, now.AddMinutes(-minutesAgo)));
        }

        yield return new(workspace, new GoldGoalSet(Guid.NewGuid(), "Sample expedition fund", 1_500_000, null, now.AddDays(18), 7, 30));
        yield return new(workspace, new CollectionGoalSet(CollectionKind.Mount, 990001, 25, null)); // Sample glider: acquired.
        yield return new(workspace, new CollectionGoalSet(CollectionKind.Pet, 990002, 20, null)); // Sample moth: not observed.
        yield return new(tailor, new ReputationGoalSet(9920001, ReputationStanding.Honored));
        yield return new(tailor, new GearUpgradeGoalSet(1, 9900001, "recipe:9900001"));
    }
}
